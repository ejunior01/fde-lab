---
title: Vercel AI SDK e Mastra
description: O agente da loja em TypeScript com o Vercel AI SDK 7 (ToolLoopAgent, Zod, aprovação de ferramentas, streaming) e com o Mastra (agentes, hooks, workflows e memória), testado com um modelo falso.
modulo: "Módulo 08 · Construção de agentes"
modulo_url: /modulo-08/
unidade: Unidade 3 de 6
atualizado: 2026-12-20
---

Boa parte dos clientes de um FDE tem o front e o backend em TypeScript. Os dois nomes que a ementa cobre ocupam camadas diferentes:

| | Vercel AI SDK | Mastra |
|---|---|---|
| O que é | Toolkit: chamadas a modelos, ferramentas, loop, streaming, integração com React | Framework: agentes, workflows, memória, armazenamento, servidor, observabilidade |
| Relação | Base | Usa a especificação de modelos do AI SDK; aceita os mesmos modelos |
| Versão testada aqui | `ai` 7.1.15 | `@mastra/core` 1.91.0 |
| Parecido com, no .NET | Microsoft.Extensions.AI + o loop do agente | Microsoft Agent Framework |

O código desta unidade é o [exemplo 08](https://github.com/ejunior01/fde-lab/tree/main/08-agente-ts). `npm run testar` roda 20 verificações com um modelo falso, sem chave.

## Vercel AI SDK

### Ferramentas com Zod

```ts
consultarPedido: tool({
  description: 'Consulta um pedido do cliente logado pelo número.',
  inputSchema: z.object({ numero: z.string().regex(/^\d+$/).describe('Só dígitos, ex.: 1001') }),
  execute: async ({ numero }) => {
    const p = pedidos.find(x => x.numero === numero && x.clienteId === clienteId);
    // Pedido de outro cliente e pedido inexistente dão a mesma resposta: não vaza o que existe.
    return p ? { numero: p.numero, produto: p.produto, situacao: p.situacao }
             : { erro: `Pedido ${numero} não encontrado.` };
  },
}),
```

O schema Zod vira o JSON Schema que o modelo recebe **e** a validação antes do `execute`. Se o modelo mandar `"10; DROP"`, o `execute` não roda e o erro de validação volta ao modelo, que pode se corrigir. O `clienteId` vem do fechamento da função, preenchido pela sessão, nunca de um campo do schema: a mesma regra do AGENTS.md.

### O agente

```ts
export function criarAgente(model: LanguageModel, clienteId: string, chamados: string[] = []) {
  return new ToolLoopAgent({
    model,
    instructions: instrucoes,
    tools: criarFerramentas(clienteId, chamados),
    // Ação com efeito colateral espera aprovação explícita de uma pessoa.
    toolApproval: { abrirChamado: 'user-approval' },
    // Trava contra loop infinito, como o MaxVoltas do exemplo 03.
    stopWhen: isStepCount(8),
  });
}
```

| Opção | O que faz |
|---|---|
| `model` | Qualquer `LanguageModel`: `anthropic('claude-haiku-5-5')`, outro provedor, ou o modelo falso dos testes |
| `stopWhen` | Condições de parada. `isStepCount(n)` conta passos (gerações do modelo), não chamadas de ferramenta; um passo pode ter várias ferramentas em paralelo. Aceita um array, e para na primeira que for verdadeira |
| `prepareStep` | Muda modelo, ferramentas ou mensagens entre passos |
| `toolApproval` | Por ferramenta: `'user-approval'`, `'approved'`, `'denied'` ou uma função que decide pela entrada e pelo contexto |

> **Mudou na versão 7**
>
> O AI SDK 7 renomeou `stepCountIs` para `isStepCount` e exige Node.js 22 ou mais recente. Exemplos antigos na internet usam a versão 5 ou 6 (com `Experimental_Agent` e `stepCountIs`). Confira a versão antes de copiar.
{: .warning }

### Aprovação humana

Com `toolApproval: 'user-approval'`, a chamada da ferramenta **não executa**: o resultado volta com uma parte `tool-approval-request`. A aplicação pergunta à pessoa e chama o agente de novo com a resposta:

```ts
const mensagens: ModelMessage[] = [{ role: 'user', content: 'Quero falar com alguém' }];
const r1 = await agente.generate({ messages: mensagens });
mensagens.push(...r1.responseMessages);

const respostas: ToolApprovalResponse[] = r1.content
  .filter(p => p.type === 'tool-approval-request')
  .map(p => ({ type: 'tool-approval-response', approvalId: p.approvalId, approved: true }));
mensagens.push({ role: 'tool', content: respostas });

const r2 = await agente.generate({ messages: mensagens }); // agora a ferramenta roda
```

O estado da conversa são as **mensagens**: elas podem ser guardadas entre requisições HTTP, como os checkpoints do exemplo 06. No React, o `useChat` mostra a aprovação como uma parte com `state: 'approval-requested'` e responde com `addToolApprovalResponse`.

### Testes com modelo falso

```ts
const model = new MockLanguageModelV4({
  doGenerate: async (opcoes) => {
    recebidos.push(opcoes.prompt);          // o que o SDK mandou ao modelo
    return respostas[recebidos.length - 1]; // pedir ferramenta, depois responder
  },
});
```

Com o prompt de cada chamada guardado, o teste confere o **comportamento do loop**: o resultado da ferramenta voltou ao modelo? O pedido de outro cliente vazou? A ferramenta com aprovação rodou antes da hora? As 12 verificações do `testar.ts` respondem a essas perguntas.

## Mastra

### O mesmo agente

```ts
return new Agent({
  id: 'atendente',
  name: 'Atendente da Loja Aurora',
  instructions: instrucoes,
  model,
  tools: { consultarPedido, abrirChamado },
  hooks: {
    // A política roda no código, antes da ferramenta: o modelo não consegue pular.
    beforeToolCall: ({ toolName }) => {
      if (toolName === 'abrirChamado' && !podeAbrirChamado())
        return { proceed: false, output: { erro: 'O cliente não confirmou a abertura do chamado.' } };
    },
  },
});
```

As ferramentas usam `createTool` com `id`, `description`, `inputSchema` (e opcionalmente `outputSchema`). O hook `beforeToolCall` é um ponto de política: retornar `{ proceed: false, output }` cancela a ferramenta, e o modelo recebe `output` como resultado. Há também `afterToolCall`, para auditoria. Para pausar e esperar uma pessoa, o Mastra oferece aprovações e `suspend()` em ferramentas e workflows.

O mesmo `MockLanguageModelV4` do AI SDK funciona no Mastra: os testes do `testar-mastra.ts` usam o mesmo modelo falso.

### Workflows

Quando os passos são conhecidos de antemão, um workflow é melhor que um agente: a ordem é fixa, cada passo tem schema e a regra de negócio não depende do modelo.

```ts
const verificarPrazo = createStep({
  id: 'verificar-prazo',
  inputSchema: pedido,
  outputSchema: pedido.extend({ dentroDoPrazo: z.boolean(), prazo: z.number() }),
  execute: async ({ inputData }) => {
    const prazo = inputData.defeito ? 90 : 7;
    return { ...inputData, prazo, dentroDoPrazo: inputData.diasDesdeEntrega <= prazo };
  },
});

export const elegibilidadeDeTroca = createWorkflow({ id: 'elegibilidade-de-troca', inputSchema: pedido, outputSchema: decidir.outputSchema })
  .then(verificarPrazo)
  .then(decidir)
  .commit();

const r = await (await elegibilidadeDeTroca.createRun()).start({ inputData: { numero: '1003', diasDesdeEntrega: 40, defeito: true } });
// r.status === 'success', r.result.elegivel === true
```

Workflows também suportam ramificação, paralelismo, suspensão e retomada. Um passo pode chamar um agente, e um agente pode usar um workflow como ferramenta: o determinístico fica no workflow, o aberto fica no agente.

### Memória

O Mastra guarda o histórico de mensagens num armazenamento configurado e oferece camadas extras:

| Camada | O que guarda |
|---|---|
| Histórico de mensagens | As mensagens e resultados de ferramentas da conversa |
| Observational memory | Um registro denso, mantido por agentes em segundo plano, que substitui o histórico bruto quando ele cresce |
| Working memory | Informação estruturada e persistente sobre o usuário ou a tarefa (nome, preferências, objetivos) |

São as mesmas ideias da [unidade de memória do módulo 03]({{ '/modulo-03/memoria-e-compactacao/' | relative_url }}): resumir quando cresce, extrair fatos estáveis, carregar só o relevante.

### Multiagente

Um agente do Mastra pode receber outros agentes em `agents: { ... }` e delegar a eles (o padrão *supervisor*). As antigas *agent networks* foram descontinuadas em favor desse padrão.

## Qual usar

| Situação | Escolha |
|---|---|
| App Next.js ou React com chat, streaming e UI de ferramentas | AI SDK (com `useChat`) |
| Um agente com poucas ferramentas dentro de um backend existente | AI SDK |
| Vários agentes, workflows com suspensão, memória persistente, servidor pronto | Mastra |
| Backend do cliente em .NET | MAF (unidade 2) |

## Verificação de conhecimento

<p class="pergunta">1. No AI SDK, <code>stopWhen: isStepCount(5)</code> limita a 5 chamadas de ferramenta?</p>
<details markdown="1"><summary>Ver resposta</summary>
Não. Limita a 5 passos, ou seja, 5 gerações do modelo. Cada passo pode conter várias chamadas de ferramenta em paralelo.
</details>

<p class="pergunta">2. Por que o <code>clienteId</code> não está no <code>inputSchema</code> de <code>consultarPedido</code>?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque tudo no schema é preenchido pelo modelo, e o modelo pode ser manipulado (injeção de prompt) para preencher o ID de outro cliente. A identidade vem da sessão, presa no fechamento da função.
</details>

<p class="pergunta">3. A regra de elegibilidade de troca deveria ficar no prompt do agente ou num workflow?</p>
<details markdown="1"><summary>Ver resposta</summary>
Num workflow (ou numa ferramenta determinística). É regra de negócio com resultado certo e errado: no código ela é testável e sempre igual; no prompt, depende de o modelo acertar a conta de dias.
</details>

## Resumo

- AI SDK é o toolkit (modelos, ferramentas, loop, streaming, UI); Mastra é o framework por cima (agentes, workflows, memória, servidor).
- Ferramentas com Zod: schema para o modelo e validação antes do `execute`.
- Aprovação: a ferramenta não roda; a aplicação devolve a resposta da pessoa nas mensagens.
- Workflows para o que é determinístico, agentes para o que é aberto.
- O mesmo modelo falso testa os dois, sem chave e sem rede.

## Referências

- Vercel. [AI SDK: Agents](https://ai-sdk.dev/docs/agents/overview), [Loop control](https://ai-sdk.dev/docs/agents/loop-control), [Tool approvals](https://ai-sdk.dev/docs/agents/tool-approvals) e [Testing](https://ai-sdk.dev/docs/ai-sdk-core/testing).
- Vercel. [Migrar do AI SDK 6 para o 7](https://ai-sdk.dev/docs/migration-guides/migration-guide-7-0).
- Mastra. [Agents](https://mastra.ai/docs/agents/overview), [Tools](https://mastra.ai/docs/agents/tools), [Workflows](https://mastra.ai/docs/workflows/overview) e [Memory](https://mastra.ai/docs/memory/overview).
- Código: [exemplo 08](https://github.com/ejunior01/fde-lab/tree/main/08-agente-ts).
