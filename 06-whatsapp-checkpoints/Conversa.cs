using System.Text;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

namespace AgenteLoja;

/// <summary>Onde a conversa parou: o último checkpoint de um turno que deu certo.</summary>
public record Estado(string CheckpointId, bool AguardandoAprovacao);

/// <summary>
/// Trata UMA mensagem recebida, como faria um webhook do WhatsApp:
/// retoma do último checkpoint bom, processa e termina. Nada fica em memória entre mensagens.
/// </summary>
public static class Conversa
{
    static readonly string[] Sim = ["sim", "s", "pode", "ok", "confirmo", "isso"];

    /// <returns>As mensagens a enviar e o novo estado. Se der erro, o estado anterior continua valendo.</returns>
    public static async Task<(List<string> Respostas, Estado Novo)> ReceberAsync(
        Workflow workflow, AIAgent[] agentes, CheckpointManager checkpoints, string sessao, string texto,
        Estado? anterior, Action<string>? log = null)
    {
        // 1) Retoma do último checkpoint BOM, não do mais recente. Um turno que falhou no meio
        //    também grava checkpoints, e retomar deles repetiria o erro para sempre.
        log?.Invoke(anterior is null ? "conversa nova" : $"retomando do checkpoint {anterior.CheckpointId}");
        await using StreamingRun execucao = anterior is null
            ? await InProcessExecution.OpenStreamingAsync(workflow, checkpoints, sessao)
            : await InProcessExecution.ResumeStreamingAsync(workflow, new CheckpointInfo(sessao, anterior.CheckpointId), checkpoints);

        // 2) Se a conversa parou esperando aprovação, esta mensagem é a resposta do cliente.
        if (anterior?.AguardandoAprovacao == true)
        {
            var (pedido, aprovacao) = await PendenteAsync(execucao)
                ?? throw new InvalidOperationException("A conversa esperava aprovação, mas o pedido não foi reemitido.");
            bool ok = Sim.Contains(texto.Trim().ToLowerInvariant().TrimEnd('.', '!'));
            log?.Invoke($"aprovação de {((FunctionCallContent)aprovacao.ToolCall).Name}: {(ok ? "sim" : "não")}");
            await execucao.SendResponseAsync(pedido.CreateResponse(aprovacao.CreateResponse(ok)));
        }
        else
        {
            await execucao.TrySendMessageAsync(new List<ChatMessage> { new(ChatRole.User, texto) });
            await execucao.TrySendMessageAsync(new TurnToken(emitEvents: true));
        }

        // 3) Lê os eventos até o workflow parar: turno concluído ou pausa pedindo aprovação.
        var respostas = new List<string>();
        var fala = new StringBuilder();
        string? agenteAtual = null;
        bool respondeu = false, aguardando = false;
        CheckpointInfo? ultimoSalvo = null;

        void FecharFala()
        {
            if (agenteAtual is not null && fala.Length > 0) respostas.Add($"{agenteAtual}: {fala.ToString().Trim()}");
            fala.Clear();
        }

        // Com blockOnPendingRequest: false, o stream termina quando o workflow fica ocioso ou pausado.
        await foreach (WorkflowEvent evento in execucao.WatchStreamAsync(blockOnPendingRequest: false))
        {
            switch (evento)
            {
                case AgentResponseUpdateEvent parte:
                    string agente = Nome(agentes, parte.ExecutorId);
                    if (agente != agenteAtual) { FecharFala(); agenteAtual = agente; }
                    foreach (var c in parte.Update.Contents.OfType<FunctionCallContent>()) log?.Invoke($"[{agente}] {c.Name}");
                    fala.Append(parte.Update.Text);
                    break;

                // Ferramenta com aprovação: pergunta ao cliente. A resposta dele chega em outro webhook.
                case RequestInfoEvent pedido when pedido.Request.TryGetDataAs(out ToolApprovalRequestContent? aprovacao):
                    FecharFala();
                    respostas.Add($"Posso fazer isto: {Descrever((FunctionCallContent)aprovacao!.ToolCall)}? Responda sim ou não.");
                    aguardando = true;
                    break;

                case WorkflowOutputEvent:
                    FecharFala();
                    respondeu = true;
                    break;

                // Um checkpoint por superstep. O que vale é o último: o turno pode ter mais de um passo
                // depois da saída (por exemplo, ao retomar uma aprovação).
                case SuperStepCompletedEvent passo when passo.CompletionInfo?.Checkpoint is { } salvo:
                    ultimoSalvo = salvo;
                    break;

                case WorkflowErrorEvent erro:
                    throw new InvalidOperationException($"O workflow falhou: {Motivo(erro.Data)}");

                case ExecutorFailedEvent falha:
                    throw new InvalidOperationException($"{Nome(agentes, falha.ExecutorId)} falhou: {Motivo(falha.Data)}");
            }
        }
        FecharFala();

        if (!(respondeu || aguardando) || ultimoSalvo is null)
            throw new InvalidOperationException("O workflow parou sem concluir o turno.");
        log?.Invoke($"turno salvo no checkpoint {ultimoSalvo.CheckpointId}");
        return (respostas, new Estado(ultimoSalvo.CheckpointId, aguardando));
    }

    // Ao retomar uma pausa, o pedido de aprovação é reemitido como evento.
    static async Task<(ExternalRequest, ToolApprovalRequestContent)?> PendenteAsync(StreamingRun execucao)
    {
        await foreach (WorkflowEvent evento in execucao.WatchStreamAsync(blockOnPendingRequest: false))
        {
            if (evento is RequestInfoEvent pedido && pedido.Request.TryGetDataAs(out ToolApprovalRequestContent? aprovacao))
                return (pedido.Request, aprovacao!);
        }
        return null;
    }

    static string Descrever(FunctionCallContent chamada) => chamada.Name switch
    {
        "abrir_chamado" => $"abrir um chamado com o resumo \"{chamada.Arguments?["resumo"]}\"",
        _ => chamada.Name,
    };

    // Com várias camadas de framework, a exceção útil costuma ser a mais interna.
    static string Motivo(object? dado) => dado is Exception e ? e.GetBaseException().Message : $"{dado}";

    // O id do executor é "<id do agente>_<sufixo>". Os ids são fixos (veja Equipe.cs).
    static string Nome(AIAgent[] agentes, string executorId) =>
        agentes.FirstOrDefault(a => executorId == a.Id || executorId.StartsWith(a.Id + "_"))?.Name ?? executorId;
}
