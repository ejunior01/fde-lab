---
title: O agent loop, provedores e streaming
description: O loop de um agente em detalhe, as condições de parada, erros e retentativas, a abstração de provedores (IChatClient e LanguageModel) e o streaming de eventos da Messages API.
modulo: "Módulo 08 · Construção de agentes"
modulo_url: /modulo-08/
unidade: Unidade 1 de 8
atualizado: 2026-12-20
---

Todo framework de agente (MAF, AI SDK, Mastra, Claude Agent SDK) esconde o mesmo loop. Esta unidade o abre por inteiro, usando o [exemplo 03](https://github.com/ejunior01/fde-lab/tree/main/03-agente-dotnet), escrito em HTTP puro justamente para que nada fique escondido.

## O loop

```
mensagens = [pergunta]
repita até N vezes:
    resposta = modelo(sistema, mensagens, ferramentas)
    se resposta não pediu ferramenta:  devolva o texto
    acrescente a resposta inteira do modelo às mensagens
    execute cada ferramenta pedida
    acrescente todos os resultados numa única mensagem do usuário
se chegou a N: desista com segurança
```

Quatro invariantes que, quebradas, geram os bugs mais comuns:

| Invariante | Por quê | Se quebrar |
|---|---|---|
| A API é **sem estado**: o histórico inteiro vai em toda chamada | O modelo não lembra de nada entre chamadas | O agente "esquece" o que acabou de fazer |
| O turno do modelo volta **intacto**, com todos os blocos | Os `tool_result` precisam referenciar os `tool_use` pelo `id` | Erro 400: resultado sem chamada correspondente |
| **Todos** os resultados de uma rodada vão numa única mensagem | O modelo pode pedir várias ferramentas em paralelo | Erro 400 ou resultado perdido |
| Falhou no meio, **desfaça** a rodada | Um `tool_use` sem `tool_result` invalida o histórico | Toda chamada seguinte falha |

No exemplo 03, a última invariante é um `try/catch` que remove as mensagens acrescentadas na rodada que falhou:

```csharp
int inicio = _mensagens.Count;
try { return await ExecutarAsync(pergunta); }
catch
{
    // Falhou no meio: desfaz a rodada para o histórico continuar válido.
    while (_mensagens.Count > inicio) _mensagens.RemoveAt(_mensagens.Count - 1);
    throw;
}
```

## Condições de parada

O `stop_reason` diz por que o modelo parou, e cada valor pede uma reação:

| `stop_reason` | Significa | O loop deve |
|---|---|---|
| `end_turn` | Terminou de responder | Devolver o texto |
| `tool_use` | Quer executar ferramentas | Executar e continuar |
| `max_tokens` | Bateu no limite de saída | Avisar que a resposta foi cortada (ou pedir para continuar) |
| `stop_sequence` | Encontrou uma sequência de parada configurada | Tratar como fim |
| `refusal` | Recusou por segurança | Não insistir; responder com uma mensagem padrão |

Além das paradas do modelo, um agente de produção precisa de **paradas suas**:

| Trava | No laboratório |
|---|---|
| Número máximo de voltas | `MaxVoltas = 8` (03), `stopWhen: isStepCount(8)` (08) |
| Orçamento de tokens | `LOJA_ORCAMENTO_TOKENS` (03, [spec 001]({{ '/modulo-07/sdd-na-pratica/' | relative_url }})) |
| Tempo máximo | `HttpClient.Timeout` de 2 minutos por chamada |
| Ferramenta que exige pessoa | Aprovação antes de `abrir_chamado` |

> **Toda parada precisa de uma saída digna**
>
> Quando uma trava dispara, o agente não deve lançar exceção para o cliente final. O exemplo 03 responde "vou passar você para um atendente humano" tanto ao estourar as voltas quanto ao estourar o orçamento.
{: .tip }

## Erros e retentativas

| Erro | Natureza | Reação |
|---|---|---|
| 429 (limite de taxa) | Temporário | Esperar o `retry-after` e repetir |
| 500, 529 (sobrecarga) | Temporário | Backoff exponencial com jitter |
| 400, 401, 403, 404 | Erro seu | Não repetir: repetir não muda nada |
| Erro dentro da ferramenta | Do domínio | Devolver ao modelo com `is_error: true`, para ele se corrigir |
| Entrada inválida da ferramenta | Do modelo | Validar e devolver o erro ao modelo, como acima |

A distinção da última linha é central: **erro de ferramenta não é exceção do agente**, é informação para o modelo. O AI SDK faz isso sozinho com o schema Zod (o teste "validação" do [exemplo 08](https://github.com/ejunior01/fde-lab/tree/main/08-agente-ts) confirma que o erro de schema volta ao modelo).

## Provedores

Cada provedor tem seu formato de mensagens e de ferramentas. Uma camada de abstração deixa o resto do código independente disso:

| Ecossistema | Abstração | Exemplo no laboratório |
|---|---|---|
| .NET | `IChatClient` (Microsoft.Extensions.AI), usado pelo MAF | 04 a 07, e o `ModeloFalso` do 09 |
| TypeScript | `LanguageModel` (especificação de modelos do AI SDK), usado também pelo Mastra | 08 |

Vantagens e limites:

| A abstração dá | A abstração não dá |
|---|---|
| Trocar de modelo ou de provedor mudando uma linha | Recursos exclusivos de um provedor sem opções específicas (cache, citações, thinking) |
| Modelo falso nos testes, sem rede | Garantia de comportamento igual: prompts e ferramentas podem precisar de ajuste por modelo |
| Middleware comum (telemetria, logs, limites) | Preços e limites iguais |

Recursos específicos passam por opções do provedor (no AI SDK, `providerOptions.anthropic`; no MEAI, `AdditionalProperties` ou o cliente nativo). Use quando o ganho compensa; por exemplo, o cache de prompt do [módulo 01]({{ '/modulo-01/janela-de-contexto-preco-e-cache/' | relative_url }}) costuma compensar sempre.

> **Testar com modelo falso**
>
> Com a abstração, o teste do loop não precisa de modelo de verdade: um modelo falso devolve "peça a ferramenta X" e depois "responda Y", e o teste confere o que o loop fez. É assim nos exemplos 03 (`ApiFalsa`), 08 (`MockLanguageModelV4`) e 09 (`ModeloFalso`).
{: .note }

## Streaming

Sem streaming, o usuário espera a resposta inteira. Com `"stream": true`, a Messages API devolve eventos SSE à medida que gera:

```
message_start            Message com content vazio
content_block_start      index 0, tipo text
content_block_delta      text_delta "Seu ped"
content_block_delta      text_delta "ido está"
content_block_stop       index 0
content_block_start      index 1, tipo tool_use
content_block_delta      input_json_delta "{\"numer"
content_block_delta      input_json_delta "o\": \"1001\"}"
content_block_stop       index 1
message_delta            stop_reason = tool_use, usage
message_stop
```

Regras para consumir o stream corretamente:

1. O `index` de cada bloco é a posição dele no `content` final. Monte a resposta por índice.
2. Os argumentos das ferramentas chegam como **pedaços de JSON**. Acumule as strings e só faça o parse no `content_block_stop`.
3. O `usage` do `message_delta` é **cumulativo**.
4. `ping` pode aparecer em qualquer ponto, e novos tipos de evento podem ser criados: ignore o que não conhece.
5. Um evento `error` (por exemplo `overloaded_error`) pode chegar no meio do stream. Com os SDKs, a leitura do stream lança exceção.

### Streaming e ferramentas

O streaming não muda o loop: quando o stream termina com `stop_reason = tool_use`, o agente executa as ferramentas e abre **outro stream** para a próxima chamada. Para o usuário, aparece texto, uma pausa (a ferramenta rodando) e mais texto. É o que o `conversar.ts` do exemplo 08 faz, inclusive parando para pedir aprovação:

```ts
for (;;) {
  const r = await agente.stream({ messages: mensagens });
  for await (const pedaco of r.textStream) process.stdout.write(pedaco);
  mensagens.push(...(await r.response).messages);

  const pedidos = (await r.content).filter(p => p.type === 'tool-approval-request');
  if (pedidos.length === 0) break;
  // pergunta à pessoa, acrescenta as respostas de aprovação e continua
}
```

Esse código foi testado contra uma API simulada que fala o formato SSE da Anthropic, com texto e argumentos de ferramenta chegando em pedaços.

## Verificação de conhecimento

<p class="pergunta">1. O agente chamou duas ferramentas, a segunda lançou exceção e o processo continuou. A próxima pergunta do usuário dá erro 400. Por quê?</p>
<details markdown="1"><summary>Ver resposta</summary>
O histórico ficou com um turno do modelo contendo dois `tool_use` sem a mensagem com os `tool_result` correspondentes. Ou a exceção da ferramenta vira um `tool_result` com `is_error: true`, ou a rodada inteira é desfeita antes de propagar o erro.
</details>

<p class="pergunta">2. No streaming, por que não dá para fazer o parse do argumento da ferramenta a cada <code>input_json_delta</code>?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque cada delta é um pedaço arbitrário de uma string JSON, sem garantia de ser JSON válido. Acumule e faça o parse no `content_block_stop` (ou use um parser de JSON parcial, se precisar mostrar o argumento enquanto chega).
</details>

<p class="pergunta">3. Vale a pena usar uma abstração de provedor se o cliente só usa Claude?</p>
<details markdown="1"><summary>Ver resposta</summary>
Em geral sim: além de deixar a troca de modelo barata, ela permite testar com modelo falso e plugar middleware comum (telemetria, limites). Recursos específicos continuam acessíveis por opções do provedor.
</details>

## Resumo

- O loop: chamar, executar ferramentas, devolver resultados, repetir, com quatro invariantes do histórico.
- Trate cada `stop_reason`, e acrescente travas suas: voltas, orçamento, tempo, aprovação.
- Repita só erros temporários; erro de ferramenta volta ao modelo.
- Abstrações de provedor (IChatClient, LanguageModel) permitem trocar modelos e testar sem rede.
- Streaming SSE: monte por índice, acumule JSON parcial, ignore eventos desconhecidos.

## Referências

- Anthropic. [Streaming messages](https://platform.claude.com/docs/en/build-with-claude/streaming).
- Anthropic. [Tool use](https://platform.claude.com/docs/en/agents-and-tools/tool-use/overview).
- Microsoft. [Microsoft.Extensions.AI](https://learn.microsoft.com/dotnet/ai/microsoft-extensions-ai).
- Vercel. [AI SDK: loop control](https://ai-sdk.dev/docs/agents/loop-control).
- Código: [Agente.cs](https://github.com/ejunior01/fde-lab/blob/main/03-agente-dotnet/Agente.cs), [conversar.ts](https://github.com/ejunior01/fde-lab/blob/main/08-agente-ts/src/conversar.ts).
