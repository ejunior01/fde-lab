using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

namespace AgenteLoja;

public record Fala(string Agente, string Texto);
public record Turno(IReadOnlyList<Fala> Falas, IReadOnlyList<string> Ferramentas)
{
    public string Especialista => Falas.Count > 0 ? Falas[^1].Agente : "nenhum";
    public string Texto => string.Join("\n", Falas.Select(f => f.Texto));
}

/// <summary>
/// Uma conversa com a equipe. Mantém uma execução do workflow aberta entre os turnos:
/// é nela que o MAF lembra quem atendeu por último (EnableReturnToPrevious).
/// </summary>
public sealed class Atendimento(Workflow workflow, AIAgent[] agentes, Func<string, bool> confirmar, Action<string>? log = null)
    : IAsyncDisposable
{
    static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    StreamingRun? _execucao;
    List<ChatMessage> _historico = []; // cópia da conversa, para reabrir a execução se ela falhar

    public async Task<Turno> ResponderAsync(string pergunta)
    {
        var mensagem = new ChatMessage(ChatRole.User, pergunta);
        bool nova = _execucao is null;
        _execucao ??= await InProcessExecution.OpenStreamingAsync(workflow);
        try
        {
            // Execução nova recebe a conversa inteira. A que já está aberta recebe só a mensagem nova.
            await _execucao.TrySendMessageAsync(nova ? [.. _historico, mensagem] : new List<ChatMessage> { mensagem });
            await _execucao.TrySendMessageAsync(new TurnToken(emitEvents: true)); // "pode responder"
            return await LerEventosAsync(_execucao);
        }
        catch
        {
            // Depois de uma falha, o estado da execução não é confiável: descarta e recomeça no próximo turno.
            await DisposeAsync();
            throw;
        }
    }

    async Task<Turno> LerEventosAsync(StreamingRun execucao)
    {
        var falas = new List<Fala>();
        var ferramentas = new List<string>();
        var texto = new StringBuilder();
        string? atual = null;

        void FecharFala()
        {
            if (atual is not null && texto.Length > 0) falas.Add(new(atual, texto.ToString().Trim()));
            texto.Clear();
        }

        await foreach (WorkflowEvent evento in execucao.WatchStreamAsync())
        {
            switch (evento)
            {
                // Pedaço da resposta de um agente. O ExecutorId diz quem está falando.
                case AgentResponseUpdateEvent parte:
                    string agente = Nome(parte.ExecutorId);
                    if (agente != atual)
                    {
                        FecharFala();
                        atual = agente;
                    }
                    foreach (var chamada in parte.Update.Contents.OfType<FunctionCallContent>())
                    {
                        ferramentas.Add(chamada.Name);
                        log?.Invoke($"[{agente}] {Legivel(chamada.Name)} {JsonSerializer.Serialize(chamada.Arguments, Json)}");
                    }
                    texto.Append(parte.Update.Text);
                    break;

                // Ferramenta com ApprovalRequiredAIFunction: o workflow pausa até você responder.
                case RequestInfoEvent pedido when pedido.Request.TryGetDataAs(out ToolApprovalRequestContent? aprovacao):
                    var call = (FunctionCallContent)aprovacao!.ToolCall;
                    bool ok = confirmar($"{call.Name} {JsonSerializer.Serialize(call.Arguments, Json)}");
                    await execucao.SendResponseAsync(pedido.Request.CreateResponse(aprovacao.CreateResponse(ok)));
                    break;

                // Fim do turno: algum agente respondeu sem passar adiante. Vem a conversa inteira.
                case WorkflowOutputEvent saida when saida.As<List<ChatMessage>>() is { } conversa:
                    FecharFala();
                    _historico = conversa;
                    return new(falas, ferramentas);

                case WorkflowErrorEvent erro:
                    throw new InvalidOperationException($"O workflow falhou: {Motivo(erro.Data)}");

                case ExecutorFailedEvent falha:
                    throw new InvalidOperationException($"{Nome(falha.ExecutorId)} falhou: {Motivo(falha.Data)}");
            }
        }
        throw new InvalidOperationException("O workflow parou sem responder.");
    }

    // Com várias camadas de framework, a exceção útil costuma ser a mais interna.
    static string Motivo(object? dado) => dado is Exception e ? (e.GetBaseException().Message) : $"{dado}";

    // As ferramentas de handoff se chamam handoff_to_<n>. Mostra para quem foi.
    string Legivel(string ferramenta) => ferramenta.StartsWith("handoff_to_") ? $"transfere ({ferramenta})" : ferramenta;

    // O id do executor é "<nome>_<guid>". Este mapa devolve o nome do agente.
    string Nome(string executorId) =>
        agentes.FirstOrDefault(a => executorId == a.Name || executorId.Contains(a.Id))?.Name
        ?? agentes.FirstOrDefault(a => a.Name is { } n && executorId.StartsWith(n + "_"))?.Name
        ?? executorId;

    public async ValueTask DisposeAsync()
    {
        if (_execucao is not null) await _execucao.DisposeAsync();
        _execucao = null;
    }
}
