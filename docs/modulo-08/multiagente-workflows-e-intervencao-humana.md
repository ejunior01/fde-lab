---
title: Um agente, vários agentes, workflows e intervenção humana
description: Quando usar workflow, agente único ou multiagente, os padrões de composição da Anthropic, custo de tokens de sistemas multiagente, aprovação humana, pausas duráveis e memória.
modulo: "Módulo 08 · Construção de agentes"
modulo_url: /modulo-08/
unidade: Unidade 4 de 8
atualizado: 2026-12-20
---

A pergunta de arquitetura mais cara de errar num projeto de agente é **quanta autonomia dar**. Esta unidade organiza as opções, do workflow fixo ao sistema multiagente, e mostra onde uma pessoa entra no meio.

## Workflow ou agente

A Anthropic, em *Building effective agents*, separa dois tipos de sistema agêntico:

| | Workflow | Agente |
|---|---|---|
| Quem decide o caminho | O seu código | O modelo |
| Previsibilidade | Alta | Menor |
| Bom para | Tarefas bem definidas, com passos conhecidos | Tarefas abertas, em que não dá para prever os passos |
| Custo e latência | Menores e estáveis | Maiores e variáveis |

O conselho do texto é começar pela solução mais simples possível e só acrescentar complexidade quando ela comprovadamente melhora o resultado. Muitas vezes, uma única chamada ao modelo com bons exemplos e recuperação de contexto resolve.

### Os padrões de composição

| Padrão | Como funciona | No laboratório |
|---|---|---|
| **Encadeamento** (prompt chaining) | Saída de um passo vira entrada do próximo, com checagens entre eles | Workflow de elegibilidade do exemplo 08 |
| **Roteamento** | Classifica a entrada e manda para um tratamento especializado | Triagem do exemplo 05 |
| **Paralelização** | Partes independentes rodam ao mesmo tempo, ou o mesmo pedido roda várias vezes para votar | — |
| **Orquestrador e trabalhadores** | Um modelo quebra a tarefa dinamicamente e distribui para outros | Subagentes de pesquisa (abaixo) |
| **Avaliador e otimizador** | Um modelo gera, outro avalia e devolve críticas, em loop | Revisor contra a spec do [módulo 07]({{ '/modulo-07/sdd-na-pratica/' | relative_url }}) |

## Um agente ou vários

### O que a Anthropic mediu

No sistema de pesquisa do Claude, um agente líder planeja e cria subagentes que pesquisam em paralelo, cada um com a própria janela de contexto. Os números publicados:

- Com Claude Opus 4 como líder e Claude Sonnet 4 como subagentes, o sistema superou um único Claude Opus 4 em 90,2% na avaliação interna de pesquisa.
- O uso de tokens, sozinho, explicou 80% da variação de desempenho; o número de chamadas de ferramenta e a escolha do modelo explicaram o resto.
- Agentes gastam cerca de 4 vezes mais tokens que uma conversa comum, e sistemas multiagente, cerca de 15 vezes.

A leitura honesta: o ganho vem em boa parte de **gastar mais tokens**, distribuídos em janelas separadas. Por isso o próprio texto conclui que sistemas multiagente só se pagam em tarefas de valor alto, em especial as de pesquisa "em largura", com várias direções independentes.

### Quando dividir

| Divida em vários agentes | Mantenha um agente |
|---|---|
| Subtarefas independentes que podem rodar em paralelo | Passos que dependem um do outro |
| Contexto de cada parte grande demais para uma janela | Tudo cabe numa janela |
| Ferramentas ou permissões muito diferentes por parte | As mesmas ferramentas servem |
| O valor da tarefa paga 15 vezes mais tokens | Atendimento de alto volume e baixo valor por conversa |

> **Handoff não é multiagente de pesquisa**
>
> A equipe do exemplo 05 (triagem e três especialistas) não roda em paralelo: só um agente fala por vez, e o handoff passa a conversa adiante. O ganho ali é **foco**: cada especialista tem um prompt e ferramentas menores. É uma forma de roteamento, não de orquestração.
{: .note }

### Os custos escondidos

- **Contexto perdido na passagem.** O subagente só sabe o que o líder escreveu na tarefa. Tarefas vagas geram trabalho duplicado ou fora do escopo.
- **Erros que se acumulam.** Um subagente errado contamina a síntese do líder.
- **Depuração mais difícil.** Sem tracing (unidade 5), é quase impossível saber qual agente errou.
- **Evals mais caros.** Cada caso roda vários agentes.

## Intervenção humana

Um agente que age no mundo precisa de pontos em que uma pessoa decide. Os três mecanismos, do mais simples ao mais robusto:

| Mecanismo | Como funciona | No laboratório |
|---|---|---|
| **Confirmação síncrona** | A ferramenta pergunta e espera, no mesmo processo | `confirmar` do exemplo 03 |
| **Aprovação como mensagem** | A ferramenta não roda; o agente devolve um pedido de aprovação, e a resposta chega numa chamada seguinte | `ApprovalRequiredAIFunction` (04), `toolApproval` (08) |
| **Pausa durável** | O estado é salvo; a resposta pode chegar horas depois, em outro processo | Checkpoints do exemplo 06, `suspend()` do Mastra |

A diferença importa em produção: num canal como WhatsApp, a pessoa responde quando quiser, e o servidor pode ter reiniciado. Só a pausa durável sobrevive a isso, e por isso o exemplo 06 salva um checkpoint e a marcação de aprovação pendente.

### O que pedir aprovação

| Sempre | Às vezes (por valor ou por risco) | Nunca |
|---|---|---|
| Enviar algo em nome do cliente, pagar, apagar, alterar contrato | Reembolso acima de um valor, ação em conta de terceiro | Consultas de leitura |

Aprovar tudo cansa a pessoa e treina o "sim" automático. Uma função que decide pela entrada (como a de `toolApproval` do AI SDK, que recebe o valor e o contexto) permite aprovar só o que é arriscado.

> **Aprovação no código**
>
> A decisão de exigir aprovação tem que estar no código da ferramenta ou do framework, nunca só no prompt ("peça confirmação antes de..."). O prompt orienta; o código garante. Os testes dos exemplos 04 e 08 verificam que a ferramenta **não roda** antes da aprovação.
{: .important }

## Memória

A memória de um agente tem as mesmas camadas em qualquer framework, tratadas em detalhe no [módulo 03]({{ '/modulo-03/memoria-e-compactacao/' | relative_url }}):

| Camada | Duração | No laboratório e nos frameworks |
|---|---|---|
| Histórico da conversa | Uma conversa | `_mensagens` (03), `AgentSession` (04), mensagens (AI SDK) |
| Estado do processo | Entre mensagens e reinícios | Checkpoints (06), workflows suspensos (Mastra) |
| Fatos de longo prazo | Entre conversas | Memory tool da API, working memory do Mastra |

## Verificação de conhecimento

<p class="pergunta">1. Um cliente quer "um time de agentes" para responder dúvidas de frete, com 50 mil conversas por dia. O que você recomendaria?</p>
<details markdown="1"><summary>Ver resposta</summary>
Começar por um agente único, ou por roteamento simples para especialistas. É tarefa de alto volume e baixo valor por conversa, em que um sistema multiagente multiplicaria o custo (cerca de 15 vezes mais tokens que uma conversa) sem ganho claro. Medir com evals antes de acrescentar agentes.
</details>

<p class="pergunta">2. Por que a confirmação síncrona do exemplo 03 não funciona num backend de WhatsApp?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque cada mensagem chega numa requisição separada, a resposta da pessoa pode demorar horas e o processo pode ter reiniciado. É preciso salvar o estado (checkpoint) com a aprovação pendente e retomar quando a resposta chegar.
</details>

<p class="pergunta">3. O que o resultado de 90,2% da Anthropic não diz?</p>
<details markdown="1"><summary>Ver resposta</summary>
Que multiagente é sempre melhor. O ganho foi medido em tarefas de pesquisa em largura, e a própria análise mostra que o uso de tokens explica a maior parte da variação. Em tarefas sequenciais ou de baixo valor, o custo extra não se paga.
</details>

## Resumo

- Workflow quando o caminho é conhecido; agente quando não é; comece pelo mais simples.
- Cinco padrões: encadeamento, roteamento, paralelização, orquestrador e trabalhadores, avaliador e otimizador.
- Multiagente ganha em tarefas paralelas e de alto valor, ao custo de muitos tokens.
- Intervenção humana: confirmação síncrona, aprovação como mensagem, pausa durável.
- A exigência de aprovação fica no código, e é testada.

## Referências

- Schluntz, E.; Zhang, B. [Building effective agents](https://www.anthropic.com/engineering/building-effective-agents). Anthropic, 2024.
- Anthropic. [How we built our multi-agent research system](https://www.anthropic.com/engineering/multi-agent-research-system).
- Microsoft. [Agent Framework: human-in-the-loop](https://learn.microsoft.com/agent-framework/).
- Vercel. [AI SDK: Tool approvals](https://ai-sdk.dev/docs/agents/tool-approvals).
- Mastra. [Human-in-the-loop](https://mastra.ai/docs/agents/human-in-the-loop).
