---
title: Microsoft Agent Framework passo a passo
description: Agente, ferramentas, sessão, aprovação humana, middleware, workflows, handoff e checkpoints no MAF, com os problemas reais encontrados nos exemplos.
modulo: "Módulo 08 · Construção de agentes"
modulo_url: /modulo-08/
unidade: Unidade 1 de 1
atualizado: 2026-12-20
---

O Microsoft Agent Framework (MAF) envolve um modelo num objeto `AIAgent` e, por cima dele, cuida do loop de ferramentas, da sessão, do contexto e dos workflows. A Microsoft o apresenta como sucessor direto do Semantic Kernel e do AutoGen, feito pelas mesmas equipes: junta as abstrações simples de agente do AutoGen aos recursos corporativos do Semantic Kernel e acrescenta workflows em grafo.

Esta unidade segue a trilha oficial "Get started" e depois mostra o que só aparece ao colocar o framework para rodar de verdade, nos exemplos [04](https://github.com/ejunior01/fde-lab/tree/main/04-agente-maf), [05](https://github.com/ejunior01/fde-lab/tree/main/05-workflow-maf) e [06](https://github.com/ejunior01/fde-lab/tree/main/06-whatsapp-checkpoints).

> **Versão usada**
>
> Pacotes `Microsoft.Agents.AI` 1.29.0, feitos para .NET 10. Os nomes de tipos e métodos abaixo foram conferidos nessa versão.
{: .note }

## As peças

| Peça | Papel | No exemplo 03, feito à mão |
|---|---|---|
| Cliente de modelo | Fala com o provedor (Anthropic, OpenAI, Azure, Ollama) | `ClaudeClient.cs` |
| `AIAgent` | O agente: instruções, ferramentas e loop | `Agente.cs` |
| `AgentSession` | Guarda o histórico da conversa | `JsonArray _mensagens` |
| Ferramentas (`AIFunction`) | Métodos C# que o modelo pode pedir | `Ferramentas.Definicoes` em JSON |
| Middleware | Intercepta execuções, como no ASP.NET Core | Log dentro do loop |
| Context providers | Injetam contexto, como memória e RAG | Ferramenta de busca comum |
| Workflows | Ligam vários agentes e funções num grafo | Não existe |

## 1. Criar e rodar um agente

Você pega o cliente de um provedor e chama `AsAIAgent`. Com o Claude:

```csharp
using Anthropic;
using Microsoft.Agents.AI;

AIAgent agente = new AnthropicClient(new() { ApiKey = chave })
    .AsAIAgent(
        model: "claude-haiku-5-5",
        instructions: "Você é um assistente cordial. Responda de forma curta.",
        name: "Assistente");

Console.WriteLine(await agente.RunAsync("Qual a maior cidade da França?"));

// Em streaming
await foreach (var parte in agente.RunStreamingAsync("Conte uma curiosidade em uma frase."))
    Console.Write(parte);
```

Trocar de provedor muda só a primeira linha. O exemplo oficial usa Azure com `AIProjectClient`, e a [unidade 3 do módulo 01]({{ '/modulo-01/tipos-de-llms-e-modelos-locais/' | relative_url }}#na-prática-um-agente-local-em-net) mostra o mesmo com Ollama.

## 2. Ferramentas

Uma ferramenta é um método C# comum. O framework gera o JSON Schema a partir da assinatura e dos atributos `[Description]`:

```csharp
[Description("Consulta situação e produto de um pedido do cliente logado.")]
object ConsultarPedido([Description("Número do pedido, só dígitos")] string numero) { ... }

var agente = cliente.AsAIAgent(
    model: modelo,
    instructions: instrucoes,
    tools: [AIFunctionFactory.Create(ConsultarPedido, "consultar_pedido")]);
```

O loop (chamar o modelo, executar a ferramenta, devolver o resultado, repetir) fica no `FunctionInvokingChatClient`, dentro do agente.

> **Revise dois padrões do loop**
>
> - O limite padrão é de **40 voltas** por requisição. Como o custo cresce com o quadrado das voltas ([unidade 2 do módulo 01]({{ '/modulo-01/janela-de-contexto-preco-e-cache/' | relative_url }}#a-armadilha-do-agente)), reduza: `agente.GetService<FunctionInvokingChatClient>()!.MaximumIterationsPerRequest = 8`.
> - Por padrão, quando uma ferramenta lança exceção, o modelo recebe só **"Function failed"** e não consegue se corrigir. Use `IncludeDetailedErrors = true` ou um middleware que devolva o motivo, e cuide para não vazar dados sensíveis na mensagem.
{: .warning }

## 3. Conversa com memória: a sessão

```csharp
AgentSession sessao = await agente.CreateSessionAsync();
Console.WriteLine(await agente.RunAsync("Meu nome é Ana e gosto de trilhas.", sessao));
Console.WriteLine(await agente.RunAsync("O que você lembra de mim?", sessao));
```

A sessão guarda o histórico e o reenvia a cada chamada. A API continua stateless: a sessão só automatiza o que o exemplo 03 faz com o `JsonArray`.

## 4. Aprovação humana

Envolva a função num `ApprovalRequiredAIFunction`. Em vez de executar, o agente devolve um `ToolApprovalRequestContent`, e você responde aprovando ou recusando:

```csharp
var tools = new List<AITool>
{
    new ApprovalRequiredAIFunction(AIFunctionFactory.Create(AbrirChamado, "abrir_chamado")),
};

var r = await agente.RunAsync(pergunta, sessao);
while (r.Messages.SelectMany(m => m.Contents).OfType<ToolApprovalRequestContent>().ToList() is { Count: > 0 } pendentes)
{
    var respostas = pendentes.Select(AIContent (p) => p.CreateResponse(PerguntarAoUsuario(p))).ToList();
    r = await agente.RunAsync(new ChatMessage(ChatRole.User, respostas), sessao);
}
```

> **Ferramentas comuns pedidas junto com uma sensível**
>
> O `FunctionInvokingChatClient` é "tudo ou nada": se uma ferramenta da resposta exige aprovação, todas viram pedido de aprovação. O MAF corrige isso por padrão: separa as que não exigem, guarda na sessão e as reinjeta como aprovadas. Você só lida com as que realmente pedem aprovação.
{: .note }

## 5. Middleware e context providers

**Middleware** envolve cada execução de ferramenta, como no pipeline do ASP.NET Core. Serve para log, métricas, autorização extra e tratamento de erro:

```csharp
agente = agenteBase.AsBuilder()
    .Use(async (_, contexto, proximo, ct) =>
    {
        log($"[{contexto.Function.Name}] {contexto.Arguments}");
        return await proximo(contexto, ct);
    })
    .Build();
```

**Context providers** injetam contexto antes da chamada ao modelo. O `TextSearchProvider` transforma qualquer busca num RAG:

- `BeforeAIInvoke`: busca antes de toda chamada e injeta os trechos.
- `OnDemandFunctionCalling`: expõe a busca como ferramenta, e o modelo decide quando usar (o modo do exemplo 04).

## 6. Workflows

Quando um agente só não basta, os workflows ligam agentes e funções num grafo:

- **Executores:** unidades tipadas que recebem uma entrada, fazem um trabalho e emitem uma saída.
- **Arestas (edges):** levam os valores de um executor a outro, podem ter condições e permitem dividir (*fan-out*) e juntar (*fan-in*).

```csharp
WorkflowBuilder builder = new(processador);
builder.AddEdge(processador, validador);
builder.AddEdge(validador, formatador);
var workflow = builder.Build();

StreamingRun run = await InProcessExecution.RunStreamingAsync(workflow, entrada);
await foreach (WorkflowEvent evt in run.WatchStreamAsync()) { /* eventos */ }
```

A execução acontece em *supersteps*: em cada passo, os executores ativos processam suas mensagens, e no fim do passo o estado pode ser salvo num **checkpoint**.

### Padrões prontos de orquestração

| Padrão | Uso |
|---|---|
| Sequencial | Cada agente trabalha sobre a saída do anterior |
| Concorrente | Vários agentes em paralelo, com um agregador no fim |
| Handoff | Um agente passa a conversa para outro, como uma transferência de atendimento |
| Group chat | Um gerente coordena uma conversa entre agentes |
| Magentic | Um gerente planeja e delega tarefas de forma dinâmica |

## 7. Handoff na prática

O exemplo 05 tem uma triagem e três especialistas:

```csharp
var workflow = AgentWorkflowBuilder.CreateHandoffBuilderWith(triagem)
    .WithHandoffs(triagem, [trocas, entregas, financeiro])
    .WithHandoffs([trocas, entregas, financeiro], triagem)
    .EnableReturnToPrevious()
    .EmitAgentResponseUpdateEvents(true)
    .Build();
```

Como funciona:

1. Para cada destino, o framework cria uma ferramenta `handoff_to_<n>` no agente de origem. A **descrição** dessa ferramenta é a `Description` do agente de destino, e é por ela que o modelo escolhe para quem passar. Descrição ruim significa roteamento ruim.
2. Quando um agente responde sem transferir, o turno acaba com um `WorkflowOutputEvent`, que traz a conversa inteira.
3. Uma ferramenta com aprovação pausa o workflow com um `RequestInfoEvent`, e você responde com `SendResponseAsync`.

> **Avalie o roteamento separado da resposta**
>
> Em sistemas multiagente, a falha mais comum é mandar a pergunta para o agente errado. O exemplo 05 tem um eval só para isso (`eval-rotas`), com casos de continuação ("e o reembolso?") que devem ficar com o mesmo especialista.
{: .tip }

## 8. Checkpoints: conversa que sobrevive entre mensagens

Num bot de WhatsApp, cada mensagem chega num webhook, possivelmente em outra instância do servidor. A conversa precisa ser salva e retomada:

```csharp
using var armazenamento = new FileSystemJsonCheckpointStore(new DirectoryInfo(pasta));
var checkpoints = CheckpointManager.CreateJson(armazenamento);

await using StreamingRun run = anterior is null
    ? await InProcessExecution.OpenStreamingAsync(workflow, checkpoints, sessao)
    : await InProcessExecution.ResumeStreamingAsync(workflow, new CheckpointInfo(sessao, anterior.CheckpointId), checkpoints);
```

O exemplo 06 faz exatamente isso, um processo por mensagem.

## Problemas reais encontrados nos exemplos

Nenhum destes aparece no tutorial oficial. Todos surgiram nos testes do laboratório.

| # | Problema | Sintoma | Solução |
|---|---|---|---|
| 1 | Sem eventos de resposta no handoff | O texto dos agentes não chegava no streaming | `.EmitAgentResponseUpdateEvents(true)` no builder |
| 2 | `EnableReturnToPrevious` sem efeito | Toda pergunta voltava à triagem | O exemplo oficial cria uma execução por turno. O estado de "quem atendeu por último" fica na execução, então é preciso mantê-la aberta, ou usar checkpoints |
| 3 | IDs de agente aleatórios | Um checkpoint de ontem não casava com o workflow de hoje | `Id = nome` fixo no `ChatClientAgentOptions` |
| 4 | Encerrar no `WorkflowOutputEvent` | A mensagem seguinte retomava do meio do turno | O checkpoint é gravado no fim do superstep, que fecha depois da saída. Ler o stream até o fim com `blockOnPendingRequest: false` |
| 5 | Retomar do checkpoint mais recente | Um erro se repetia para sempre | Um turno que falha também grava checkpoints. Guardar um ponteiro para o último checkpoint **bom**, como um commit |
| 6 | Pendência invisível ao retomar | O "sim" do cliente virava mensagem nova | Logo depois de retomar, o status não mostra a aprovação pendente. Guardar essa informação no próprio estado da conversa |
| 7 | Membro experimental | Erro de compilação MEAI001 | `ToolApprovalRequestContent.RequiresConfirmation` é experimental. Evitar, ou suprimir o aviso conscientemente |

> **O que o framework não resolve por você**
>
> - **Autorização:** quem pode ver qual pedido é regra do seu código. No exemplo 04, um pedido de outro cliente recebe a mesma resposta de pedido inexistente.
> - **Qualidade:** instruções, descrições de ferramentas e evals continuam sendo trabalho seu.
> - **Produção:** concorrência por conversa, webhooks repetidos e retenção de dados pessoais ficam por sua conta.
{: .important }

## Quando usar o MAF e quando escrever à mão

| Escreva à mão (exemplo 03) | Use o MAF (exemplos 04 a 06) |
|---|---|
| Para entender o que trafega | Quando precisa de sessão, aprovação e middleware |
| Zero dependências | Para trocar de modelo sem reescrever |
| Um agente simples | Vários agentes, workflows e checkpoints |
| Controle total do prompt e do cache | Telemetria com OpenTelemetry pronta |

## Verificação de conhecimento

<p class="pergunta">1. Seu agente MAF chama uma ferramenta que lança exceção, e o modelo tenta a mesma chamada três vezes seguidas. O que está acontecendo e como corrigir?</p>
<details markdown="1"><summary>Ver resposta</summary>
Por padrão, o modelo recebe só "Function failed", sem o motivo, então não sabe o que mudar. Ligue `IncludeDetailedErrors` ou use um middleware que devolva uma mensagem de erro útil e segura. O limite de erros consecutivos do loop (3, por padrão) é o que encerra a tentativa.
</details>

<p class="pergunta">2. No handoff, a triagem manda perguntas de garantia para o especialista em entregas. Onde você olha primeiro?</p>
<details markdown="1"><summary>Ver resposta</summary>
Na `Description` dos agentes, porque ela vira a descrição da ferramenta de handoff que o modelo lê para decidir. Deixe claro que "garantia, defeito e produto quebrado" são do especialista em trocas. Depois, adicione esses casos ao `eval-rotas` para não regredir.
</details>

<p class="pergunta">3. Por que o exemplo 06 não usa o `GetLatestCheckpointAsync` para retomar a conversa?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque um turno que falha no meio também grava checkpoints. Retomar do mais recente levaria a conversa para um estado quebrado, e o erro se repetiria em toda mensagem. O exemplo guarda o ID do último checkpoint de um turno bem-sucedido e só o avança quando o turno termina.
</details>

## Resumo

- O MAF dá agente, sessão, ferramentas, aprovação, middleware, context providers e workflows sobre qualquer `IChatClient`.
- Revise os padrões: 40 voltas e erro genérico de ferramenta.
- Handoff roteia pela descrição dos agentes. Avalie o roteamento com evals próprios.
- Checkpoints permitem conversas entre processos, mas exigem IDs fixos, leitura do stream até o fim e um ponteiro para o último estado bom.

## Referências

- Microsoft Learn. [Microsoft Agent Framework: visão geral](https://learn.microsoft.com/agent-framework/overview/).
- Microsoft Learn. [Your first agent](https://learn.microsoft.com/agent-framework/get-started/your-first-agent), [Add tools](https://learn.microsoft.com/agent-framework/get-started/add-tools) e [Multi-turn conversations](https://learn.microsoft.com/agent-framework/get-started/multi-turn).
- Microsoft Learn. [Tool approval](https://learn.microsoft.com/agent-framework/agents/tools/tool-approval).
- Microsoft Learn. [Anthropic agents](https://learn.microsoft.com/agent-framework/agents/providers/anthropic).
- Microsoft Learn. [Workflows: conceitos](https://learn.microsoft.com/agent-framework/concepts/workflows/) e [Builder and execution](https://learn.microsoft.com/agent-framework/concepts/workflows/builder-and-execution).
- Microsoft Learn. [Handoff orchestration](https://learn.microsoft.com/agent-framework/workflows/orchestrations/handoff).
- Código: exemplos [04](https://github.com/ejunior01/fde-lab/tree/main/04-agente-maf), [05](https://github.com/ejunior01/fde-lab/tree/main/05-workflow-maf) e [06](https://github.com/ejunior01/fde-lab/tree/main/06-whatsapp-checkpoints) do laboratório.
