---
title: Orçamento de tokens e handoffs
description: Como medir e orçar tokens por componente, as alavancas de custo, quando vale usar vários agentes, e como passar contexto entre agentes e entre sessões.
modulo: "Módulo 03 · Context Engineering"
modulo_url: /modulo-03/
unidade: Unidade 3 de 3
atualizado: 2026-12-20
---

Contexto é ao mesmo tempo qualidade e custo. Esta unidade trata da parte de custo: como medir, como orçar, quais alavancas cortam gasto sem perder qualidade e como dividir o trabalho entre agentes e sessões sem perder informação no caminho.

## Medir antes de otimizar

### Antes da chamada: contar tokens

A API tem um endpoint gratuito para contar tokens: `POST /v1/messages/count_tokens`. Ele aceita o mesmo formato de uma mensagem (sistema, ferramentas, imagens e PDFs em base64) e devolve `{ "input_tokens": N }`.

- É uma **estimativa**: o número real pode variar um pouco.
- Tem limite de requisições próprio, separado da criação de mensagens.
- **Recontar ao trocar de modelo:** o tokenizer dos modelos a partir do Claude 4.7 gera cerca de 30% mais tokens para o mesmo texto.

### Depois da chamada: ler o `usage`

| Campo | O que soma |
|---|---|
| `input_tokens` | Entrada sem cache |
| `cache_creation_input_tokens` | Entrada gravada no cache |
| `cache_read_input_tokens` | Entrada lida do cache |
| `output_tokens` | Saída, **incluindo raciocínio** |
| `output_tokens_details.thinking_tokens` | Quanto da saída foi raciocínio |

> **Registre por turno, por conversa e por cliente**
>
> Sem esses números em log, não dá para saber onde o dinheiro vai. No MAF, o `AgentResponse.Usage` traz os totais. Um middleware pode registrá-los com o ID da conversa.
{: .tip }

## Montar um orçamento por componente

Um orçamento divide a janela (e o custo) entre as partes do contexto. Um exemplo para o agente do exemplo 03, num turno típico:

| Componente | Tokens (estimativa) | Muda? | Alavanca |
|---|---|---|---|
| Prompt de sistema | 300 | Não | Cache |
| Definições de 3 ferramentas | 600 | Não | Cache, menos ferramentas |
| Perfil do cliente (longo prazo) | 200 | Por cliente | Manter em fatos curtos |
| Histórico | 500 a 8.000 | Cresce | Compactação |
| Resultados de ferramentas | 0 a 3.000 | Cresce | Limpeza, resposta concisa |
| Pergunta atual | 50 | Sim | — |
| **Saída** (com raciocínio) | 200 a 2.000 | Sim | `max_tokens`, `effort` |

> **Os números da tabela são ilustrativos**
>
> Meça os do seu agente com o endpoint de contagem e com o `usage`. O exercício importa mais que os valores: ele mostra qual componente vai explodir primeiro (quase sempre o histórico e os resultados de ferramentas).
{: .note }

### Limites duros no código

Um orçamento só vale se for aplicado. Alguns limites que o laboratório já usa ou deveria usar:

| Limite | Onde | Exemplo |
|---|---|---|
| Voltas por pergunta | Loop do agente | `MaxVoltas = 8` (exemplo 03), `MaximumIterationsPerRequest = 8` (MAF) |
| Tamanho da resposta | Requisição | `max_tokens` |
| Tamanho do retorno de ferramenta | Código da ferramenta | No máximo 3 trechos de política |
| Tokens por conversa | Seu código | Compactar ao passar do limite |
| Gasto por cliente ou por dia | Seu código | Bloquear ou rebaixar o modelo |

## As alavancas de custo, em ordem de esforço

| Alavanca | Economia típica | Esforço | Risco para a qualidade |
|---|---|---|---|
| Prompt caching | Grande na entrada repetida | Baixo | Nenhum |
| Limitar voltas e `max_tokens` | Corta casos extremos | Baixo | Baixo |
| Retornos de ferramenta enxutos | Média, cumulativa | Baixo | Baixo |
| `effort` mais baixo ou sem raciocínio em tarefas simples | Grande na saída | Baixo | Medir com evals |
| Batch API para tarefas assíncronas | 50% | Médio | Nenhum (só latência) |
| Limpeza de resultados de ferramenta | Média em conversas longas | Médio | Baixo, cuidado com o cache |
| Compactação | Grande em conversas longas | Médio | Perder detalhes |
| Rotear por modelo (barato para triagem) | Grande | Alto | Medir com evals de rota |

## Vários agentes: quando o custo compensa

### O que a Anthropic mediu

No relato sobre o sistema de pesquisa multiagente da Anthropic, três números chamam a atenção:

- No benchmark de pesquisa usado (BrowseComp), **a quantidade de tokens gastos explicou cerca de 80% da variação de desempenho**. Número de chamadas de ferramenta e escolha de modelo explicaram quase todo o resto.
- Agentes gastam cerca de **4 vezes** mais tokens que um chat comum. Sistemas multiagente gastam cerca de **15 vezes** mais.
- Paralelizar subagentes e chamadas de ferramenta reduziu o tempo de pesquisas complexas em até 90%.

A conclusão do próprio texto é que sistemas multiagente funcionam principalmente porque permitem **gastar tokens suficientes** para resolver o problema, espalhados por várias janelas limpas.

### Quando vale e quando não vale

| Vale a pena | Não vale |
|---|---|
| Valor da tarefa alto o bastante para pagar o custo extra | Tarefas baratas e frequentes |
| Muito trabalho paralelizável (pesquisar várias fontes) | Trabalho sequencial com muitas dependências |
| Informação que não cabe numa janela só | Tarefas que precisam de contexto compartilhado o tempo todo |
| Muitas ferramentas complexas | A maior parte do trabalho de programação, segundo o mesmo texto |

> **O seu exemplo 05 não é desse tipo**
>
> Na triagem com especialistas, só um agente trabalha por vez, e a conversa passa inteira de um para o outro. O ganho ali não é gastar mais tokens em paralelo: é **isolar o escopo** (cada especialista só vê as próprias políticas e ferramentas) e permitir modelos diferentes por papel.
{: .note }

### Subagentes como filtros de contexto

O padrão orquestrador-trabalhador funciona assim:

1. Um agente principal planeja e divide o trabalho.
2. Cada subagente trabalha numa **janela limpa**, podendo gastar dezenas de milhares de tokens explorando.
3. Cada um devolve só um **resumo condensado**, tipicamente de 1 mil a 2 mil tokens.
4. O principal junta os resumos e sintetiza.

O detalhe da exploração fica isolado no subagente, e o principal mantém a janela limpa para a síntese.

Uma variação útil é o **padrão de artefato**: o subagente grava o resultado completo num armazenamento externo e devolve só uma referência leve. Assim nada se perde passando pelo coordenador.

### Como delegar bem

As lições de prompt do mesmo relato, que valem para qualquer delegação entre agentes:

- **Cada subagente precisa de:** objetivo, formato de saída, orientação sobre ferramentas e fontes, e limites claros da tarefa. Instruções vagas geraram trabalho duplicado.
- **Esforço proporcional à pergunta:** uma consulta simples usa um agente com 3 a 10 chamadas de ferramenta, uma comparação usa de 2 a 4 subagentes, e uma pesquisa complexa pode passar de 10.
- **Buscas amplas primeiro, depois afunilar.**

## Handoffs entre agentes

Passar o atendimento de um agente para outro levanta uma pergunta: **quanto contexto passa junto?**

| Estratégia | Passa | Bom para | Risco |
|---|---|---|---|
| Conversa inteira | Tudo | Continuidade total | O especialista herda ruído e custo |
| Conversa sem chamadas de ferramenta | Mensagens, sem os detalhes técnicos | O padrão do handoff do MAF | Perde resultados que o próximo precisaria |
| Resumo estruturado | Um bloco curto: quem, o quê, o que já foi feito | Especialistas com escopo bem diferente | O resumo pode perder algo |
| Referência a artefato | Um ID ou caminho | Resultados grandes | O próximo precisa saber ler o artefato |

No MAF, o handoff passa a conversa e, por padrão, **filtra só as chamadas de handoff** (`HandoffToolCallFilteringBehavior.HandoffOnly`). Há também a opção de filtrar todas as chamadas de ferramenta (`All`) ou nenhuma (`None`).

Um formato de resumo para handoff que funciona bem em atendimento:

```text
<handoff>
  cliente: C-01 (Ana)
  pedido: 1002 — Cafeteira, entregue há 5 dias
  problema: quer devolver por arrependimento
  já feito: confirmado que está no prazo de 7 dias [trocas.md]
  pendente: abrir a devolução
</handoff>
```

## Handoffs entre sessões

Uma sessão nova (outro dia, outro processo, outra janela) precisa recomeçar sabendo o essencial. As técnicas:

- **Plano salvo em memória:** no sistema de pesquisa da Anthropic, o agente principal grava o plano na memória porque o contexto acima de 200 mil tokens seria truncado.
- **Fases resumidas:** ao terminar uma fase, o agente resume e guarda o essencial fora da janela.
- **Subagentes novos com passagem de bastão:** para conversas muito longas, inicia-se um agente com contexto limpo, levando só o resumo.
- **Notas estruturadas:** o agente mantém um arquivo de progresso (como um `NOTES.md` ou uma lista de tarefas) e o lê ao recomeçar. A Anthropic cita um agente jogando Pokémon por horas que mantinha contagens e mapas em notas e retomava depois de reinícios de contexto.

| Técnica | Melhor para |
|---|---|
| Compactação | Conversas com muito vai-e-vem |
| Notas estruturadas | Trabalho com marcos claros |
| Subagentes | Pesquisa e análise que se beneficiam de exploração paralela |

## Experimento

> **Para fazer no laboratório**
>
> 1. Adicione ao exemplo 05 um middleware que registra, por turno, os tokens de entrada, de saída e de cache de cada agente.
> 2. Rode o `eval-rotas` e monte uma tabela: quanto custa um turno na triagem, e quanto num especialista?
> 3. Troque a triagem por um modelo mais barato e rode o `eval-rotas` de novo. O roteamento piorou? Quanto economizou?
{: .tip }

## Verificação de conhecimento

<p class="pergunta">1. Seu agente custa o dobro do esperado. Os logs mostram que 70% dos tokens de entrada são resultados de ferramenta. Quais as duas primeiras alavancas?</p>
<details markdown="1"><summary>Ver resposta</summary>
Enxugar o retorno das ferramentas (menos campos, formato conciso, paginação) e limpar resultados antigos (context editing, com `keep` e `clear_at_least`). As duas atacam a parte que mais cresce, sem mexer na lógica do agente.
</details>

<p class="pergunta">2. Um colega quer transformar o atendimento do exemplo 03 num sistema com cinco agentes em paralelo "para ficar mais inteligente". O que você responde?</p>
<details markdown="1"><summary>Ver resposta</summary>
Que multiagente melhora principalmente porque gasta mais tokens em paralelo, e custa cerca de 15 vezes mais que um chat. Atendimento é uma tarefa sequencial, com contexto compartilhado e valor baixo por mensagem: o perfil oposto ao que compensa. Melhor investir em ferramentas, contexto e evals. Se o objetivo for escopo, a triagem com especialistas do exemplo 05 resolve sem paralelismo.
</details>

<p class="pergunta">3. No handoff para o especialista em trocas, a triagem passa a conversa inteira com 40 mensagens. O que você mudaria?</p>
<details markdown="1"><summary>Ver resposta</summary>
Passar um resumo estruturado (cliente, pedido, problema, o que já foi feito, o que falta) em vez das 40 mensagens. O especialista recebe o essencial com menos tokens e menos distratores. Se precisar de detalhes, pode consultar o pedido de novo.
</details>

<p class="pergunta">4. Por que o endpoint de contagem de tokens não substitui o <code>usage</code> da resposta?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque ele é uma estimativa da entrada antes da chamada. O `usage` diz o que foi efetivamente cobrado, incluindo saída, raciocínio e o efeito do cache. Use a contagem para planejar e validar limites, e o `usage` para medir e cobrar.
</details>

## Resumo

- Meça antes de otimizar: conte tokens antes, leia o `usage` depois, registre por conversa e por cliente.
- Monte um orçamento por componente e aplique limites duros no código.
- As alavancas mais baratas: cache, limites, retornos enxutos e `effort` adequado.
- Multiagente compensa quando o valor é alto e o trabalho é paralelo. O custo é cerca de 15 vezes o de um chat.
- Subagentes funcionam como filtros: exploram em janela limpa e devolvem um resumo curto.
- Em handoffs, decida o que passa: conversa, conversa filtrada, resumo ou referência.

## Referências

- Anthropic. [How we built our multi-agent research system](https://www.anthropic.com/engineering/multi-agent-research-system).
- Anthropic. [Effective context engineering for AI agents](https://www.anthropic.com/engineering/effective-context-engineering-for-ai-agents).
- Anthropic. [Token counting](https://platform.claude.com/docs/en/build-with-claude/token-counting).
- Anthropic. [Prompt caching](https://platform.claude.com/docs/en/build-with-claude/prompt-caching) e [Context editing](https://platform.claude.com/docs/en/build-with-claude/context-editing).
- Microsoft Learn. [Handoff orchestration](https://learn.microsoft.com/agent-framework/workflows/orchestrations/handoff).
