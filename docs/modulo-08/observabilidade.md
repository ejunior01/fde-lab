---
title: Observabilidade de agentes
description: Traces, métricas e logs de agentes com OpenTelemetry e as convenções gen_ai, spans de agente, chamada ao modelo e ferramenta, dados sensíveis e o que monitorar em produção.
modulo: "Módulo 08 · Construção de agentes"
modulo_url: /modulo-08/
unidade: Unidade 5 de 8
atualizado: 2026-12-20
---

Um agente em produção falha de formas que um log comum não mostra: escolheu a ferramenta errada, entrou em loop, gastou dez vezes o normal, respondeu algo que nenhum documento dizia. Para responder "o que aconteceu nessa conversa?", é preciso ver cada chamada ao modelo e cada ferramenta, em ordem, com tempos e tokens. Isso é **tracing**.

## OpenTelemetry e as convenções gen_ai

O OpenTelemetry (OTel) é o padrão aberto de telemetria. As **convenções semânticas de GenAI** definem nomes comuns para spans e atributos de sistemas de IA, para que qualquer framework instrumentado apareça igual em qualquer ferramenta de observabilidade. Elas ainda estão marcadas como **em desenvolvimento**, então nomes podem mudar entre versões.

### Os spans de um agente

| Span | `gen_ai.operation.name` | Representa |
|---|---|---|
| `invoke_agent {nome}` | `invoke_agent` | Uma execução do agente inteiro |
| `chat {modelo}` | `chat` | Uma chamada ao modelo |
| `execute_tool {ferramenta}` | `execute_tool` | Uma execução de ferramenta |
| `invoke_workflow` | `invoke_workflow` | Uma execução de workflow |

### Atributos principais

| Atributo | Exemplo | Para quê |
|---|---|---|
| `gen_ai.provider.name` | `anthropic` | Filtrar por provedor |
| `gen_ai.request.model` e `gen_ai.response.model` | `claude-haiku-5-5` | Custo e comparação de modelos |
| `gen_ai.usage.input_tokens` e `gen_ai.usage.output_tokens` | `120`, `18` | Custo por chamada e por conversa |
| `gen_ai.response.finish_reasons` | `["tool_calls"]` | Achar cortes por limite e recusas |
| `gen_ai.tool.name` e `gen_ai.tool.call.id` | `consultar_pedido` | Ver quais ferramentas o agente usa |
| `gen_ai.agent.name` e `gen_ai.agent.id` | `atendente` | Separar agentes numa equipe |
| `gen_ai.conversation.id` | `conv-42` | Juntar todos os traces de uma conversa |

## No laboratório

O [exemplo 09](https://github.com/ejunior01/fde-lab/tree/main/09-observabilidade) instrumenta o agente do MAF e roda com um modelo falso (um `IChatClient` que pede a ferramenta e depois responde), então funciona sem chave.

```csharp
AIAgent agente = modelo
    .AsBuilder()
    .UseOpenTelemetry(sourceName: Fonte, configure: c => c.EnableSensitiveData = false)  // spans "chat"
    .Build()
    .AsAIAgent(new ChatClientAgentOptions { Id = "atendente", Name = "atendente", ChatOptions = ... })
    .AsBuilder()
    .UseOpenTelemetry(sourceName: Fonte)                                                // span "invoke_agent"
    .Build();
```

E o provedor de traces, que escuta a mesma fonte:

```csharp
Sdk.CreateTracerProviderBuilder()
    .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("loja-aurora-atendimento"))
    .AddSource(Fonte, "*Microsoft.Extensions.AI*", "*Microsoft.Agents.AI*")
    .AddInMemoryExporter(spans)   // nos testes; em produção, AddOtlpExporter()
    .Build();
```

A árvore que sai (resumida):

```
atendimento                                   gen_ai.conversation.id=conv-42
  invoke_agent atendente(atendente)           input_tokens=280  output_tokens=30
    chat modelo-falso                         finish_reasons=["tool_calls"]  input_tokens=120
    execute_tool consultar_pedido             tool.call.id=call-1
    chat modelo-falso                         finish_reasons=["stop"]        input_tokens=160
```

Ela mostra o loop da [unidade 1]({{ '/modulo-08/agent-loop-provedores-e-streaming/' | relative_url }}) de fora: duas chamadas ao modelo com uma ferramenta no meio, e o span do agente somando os tokens.

### Telemetria também se testa

O exemplo termina com seis checagens sobre os próprios spans: existe um `invoke_agent`, existem dois `chat`, existe um `execute_tool consultar_pedido`, os tokens somam 280, tudo está no mesmo trace, e **não há conteúdo sensível**. Testes assim garantem que uma atualização de pacote não quebre os painéis em silêncio.

## Dados sensíveis

Com `EnableSensitiveData = true`, os spans passam a carregar prompts, respostas e argumentos de ferramentas. Ajuda muito a depurar, e é um risco sério: tudo isso vai para o backend de observabilidade, com outra política de acesso e retenção.

No exemplo 09, `LOJA_TELEMETRIA_SENSIVEL=1` liga a captura, e a sexta checagem falha de propósito, porque o número do pedido aparece nos atributos:

```
FALHA sem conteúdo sensível nos spans
1 falha(s).
```

> **Regra prática**
>
> Desligado em produção, ligado só em desenvolvimento ou em amostras com consentimento e mascaramento. Mesmo desligado, nomes de ferramentas e contagens de tokens continuam lá, que é o que a maior parte das investigações precisa.
{: .warning }

## Para onde mandar

O exportador OTLP envia para qualquer backend compatível. Para desenvolvimento local, o **Aspire Dashboard** sobe num container e mostra traces, métricas e logs:

```bash
docker run --rm -p 18888:18888 -p 4317:18889 mcr.microsoft.com/dotnet/aspire-dashboard
OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317 dotnet run -- otlp
```

Em produção, o destino é o que o cliente já usa (Azure Monitor, Grafana, Datadog, Honeycomb, ferramentas de LLM como Langfuse). Seguir as convenções evita ficar preso a um fornecedor.

## O que monitorar

| Sinal | Como medir | Alerta típico |
|---|---|---|
| Custo | Soma de tokens por conversa e por dia, vezes o preço | Conversa acima do orçamento; dia acima da média |
| Latência | Duração de `invoke_agent` e do primeiro token | p95 acima do combinado |
| Voltas por conversa | Número de spans `chat` por `invoke_agent` | Muitas conversas batendo no limite de voltas |
| Erros | Spans com status de erro, `finish_reasons` com `max_tokens` | Taxa de 429 ou 529 subindo |
| Uso de ferramentas | Contagem por `gen_ai.tool.name` | Ferramenta que deixou de ser usada (prompt quebrou?) |
| Transferências para humano | Contagem da resposta de transferência | Pico depois de um deploy |

A Anthropic conta que, no sistema multiagente de pesquisa, monitorar os **padrões de decisão** dos agentes (e não só falhas) foi o que permitiu diagnosticar problemas sem ler cada conversa.

## Verificação de conhecimento

<p class="pergunta">1. O custo diário dobrou depois de um deploy, sem aumento de conversas. Que sinal você olharia primeiro?</p>
<details markdown="1"><summary>Ver resposta</summary>
O número de spans `chat` por `invoke_agent` (voltas por conversa) e os tokens de entrada por chamada. Um prompt ou uma ferramenta que passou a falhar faz o agente dar mais voltas, e cada volta reenvia o histórico.
</details>

<p class="pergunta">2. Por que não ligar <code>EnableSensitiveData</code> em produção "só para garantir"?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque prompts, respostas e argumentos passam a ir para o backend de observabilidade, com outra política de acesso e retenção: dados pessoais de clientes ficam expostos a mais gente e por mais tempo. Use amostras, mascaramento e consentimento quando o conteúdo for necessário.
</details>

<p class="pergunta">3. Para que serve <code>gen_ai.conversation.id</code>?</p>
<details markdown="1"><summary>Ver resposta</summary>
Para juntar todos os traces de uma mesma conversa, que podem estar em várias requisições (por exemplo, uma por mensagem de WhatsApp). Sem ele, cada mensagem aparece isolada.
</details>

## Resumo

- Tracing mostra cada chamada ao modelo e cada ferramenta, em ordem, com tempo e tokens.
- As convenções `gen_ai` do OpenTelemetry padronizam spans (`invoke_agent`, `chat`, `execute_tool`) e atributos.
- No MAF, `UseOpenTelemetry` no cliente de chat e no agente; o provedor escuta a mesma fonte.
- Dados sensíveis desligados em produção, e telemetria também tem teste.
- Monitore custo, latência, voltas, erros, uso de ferramentas e transferências.

## Referências

- OpenTelemetry. [Semantic conventions for GenAI agent and framework spans](https://opentelemetry.io/docs/specs/semconv/gen-ai/gen-ai-agent-spans/) e [GenAI spans](https://opentelemetry.io/docs/specs/semconv/gen-ai/gen-ai-spans/).
- Microsoft. [Agent Framework: observability](https://learn.microsoft.com/agent-framework/agents/observability).
- Microsoft. [Aspire Dashboard standalone](https://learn.microsoft.com/dotnet/aspire/fundamentals/dashboard/standalone).
- Anthropic. [How we built our multi-agent research system](https://www.anthropic.com/engineering/multi-agent-research-system).
- Código: [exemplo 09](https://github.com/ejunior01/fde-lab/tree/main/09-observabilidade).
