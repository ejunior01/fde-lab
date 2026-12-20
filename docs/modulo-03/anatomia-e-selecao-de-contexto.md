---
title: Anatomia e seleção do contexto
description: O que limita o contexto na prática, como desenhar prompt de sistema, ferramentas e exemplos, e como decidir o que recuperar antes e o que deixar o agente buscar.
modulo: "Módulo 03 · Context Engineering"
modulo_url: /modulo-03/
unidade: Unidade 1 de 3
atualizado: 2026-12-20
---

Prompt engineering é escrever bem as instruções. **Context engineering** é decidir tudo o que entra na janela a cada chamada: instruções, ferramentas, dados externos, histórico e resultados de ferramentas. A Anthropic trata a segunda como evolução natural da primeira, por um motivo simples: agentes rodam em loop e geram, a cada volta, dados que talvez sejam úteis na próxima. A curadoria deixa de ser um trabalho feito uma vez e passa a acontecer a cada chamada.

Esta unidade cobre os limites que motivam essa curadoria, as partes do contexto que você controla e as estratégias para decidir o que recuperar.

## Os limites, na prática

A [unidade 2 do módulo 01]({{ '/modulo-01/janela-de-contexto-preco-e-cache/' | relative_url }}#por-que-mais-contexto-não-é-melhor) apresentou o *context rot* e o efeito "perdido no meio". Dois resultados ajudam a entender o tamanho do problema.

### O estudo Context Rot (Chroma, 2025)

O relatório técnico da Chroma avaliou 18 modelos em tarefas **deliberadamente simples**, variando só o tamanho da entrada. As conclusões principais:

- Os modelos não usam o contexto de forma uniforme: o desempenho fica cada vez menos confiável conforme a entrada cresce, mesmo quando a tarefa não fica mais difícil.
- Quanto menos a informação procurada se parece com a pergunta, mais rápido o desempenho cai com o tamanho.
- Um único trecho "distrator", parecido com a resposta mas errado, já reduz o acerto. Vários distratores pioram mais.
- A estrutura do texto ao redor também muda o resultado, de formas pouco intuitivas.

> **Cuidado com a fonte**
>
> A Chroma vende um banco vetorial e tem interesse em mostrar que recuperação importa. Os resultados, porém, são reproduzíveis (o código está público) e batem com os de outros grupos, como o *Lost in the Middle*.
{: .note }

### Por que isso acontece

A Anthropic aponta duas causas:

1. **Arquitetura:** cada token se relaciona com todos os outros, o que gera n² relações. Com contexto longo, essa capacidade fica "esticada".
2. **Distribuição de treino:** os modelos veem sequências curtas com muito mais frequência que longas, então têm menos prática com dependências de longo alcance. Técnicas para estender o contexto, como interpolar a codificação de posição, funcionam com alguma perda de precisão.

O resultado é um **gradiente**, não um corte: o modelo não para de funcionar num tamanho fixo, ele vai ficando menos preciso.

> **O princípio que guia o módulo**
>
> Encontrar o **menor conjunto de tokens de alto sinal** que torne provável o resultado desejado.
{: .important }

## Anatomia do contexto de um agente

| Parte | Quem controla | Muda a cada chamada? |
|---|---|---|
| Prompt de sistema | Você | Não (e não deve, por causa do cache) |
| Definições de ferramentas | Você | Não |
| Exemplos | Você | Raramente |
| Dados recuperados (RAG, banco) | Você ou o agente | Sim |
| Histórico da conversa | Acumula sozinho | Cresce |
| Resultados de ferramentas | O mundo externo | Cresce, e é a parte que mais incha |

### Prompt de sistema: a altitude certa

A Anthropic descreve duas falhas opostas:

| Baixo demais | Alto demais |
|---|---|
| Lógica de "se acontecer X, faça Y" codificada no prompt | Orientação vaga, que pressupõe um contexto que o modelo não tem |
| Frágil: quebra no primeiro caso não previsto | O modelo inventa o que falta |
| Difícil de manter | Comportamento imprevisível |

A altitude certa dá **princípios e critérios** específicos o bastante para guiar, e flexíveis o bastante para o modelo decidir.

Recomendações do mesmo material:

- **Organize em seções**, com tags XML ou títulos Markdown: contexto, instruções, uso de ferramentas, formato de saída.
- **Comece mínimo e cresça por falhas observadas.** Escreva o mínimo, teste, e acrescente instruções e exemplos só para corrigir erros reais.
- **Mínimo não quer dizer curto.** Quer dizer sem nada que não ajude.

Aplicando ao exemplo 03:

```text
Ruim (baixo demais):
  Se o cliente disser "troca", chame buscar_politicas com "troca".
  Se disser "devolver", chame buscar_politicas com "devolução".
  ...

Ruim (alto demais):
  Seja um ótimo atendente e ajude o cliente.

Melhor (o que o exemplo 03 usa):
  Antes de falar de prazos, trocas, frete, pagamento ou garantia,
  consulte buscar_politicas. Não responda de cabeça.
  Use somente o que as ferramentas devolverem. Se não estiver lá,
  diga que não sabe e ofereça abrir um chamado.
```

### Ferramentas: o espaço de ação do agente

As ferramentas definem o que o agente pode fazer, e cada uma ocupa contexto em toda chamada. Os princípios do artigo da Anthropic sobre ferramentas para agentes:

| Princípio | Na prática |
|---|---|
| **Poucas e bem escolhidas** | Uma ferramenta por fluxo de alto impacto, não uma por endpoint da API. Por exemplo, `agendar_evento` em vez de `listar_usuarios` + `listar_eventos` + `criar_evento` |
| **Sem sobreposição** | Se uma pessoa não sabe dizer qual ferramenta usar, o agente também não sabe |
| **Nomes com prefixo** | `pedidos_consultar`, `pedidos_cancelar`: o agrupamento ajuda a escolher. Teste se prefixo ou sufixo funciona melhor no seu caso |
| **Retorno com sinal** | Nomes e tipos legíveis em vez de UUIDs e códigos internos, o que reduz alucinação |
| **Opção de resposta curta** | Um parâmetro como `formato` com os valores `"conciso"` ou `"detalhado"`. No exemplo do artigo, a resposta concisa usou cerca de um terço dos tokens |
| **Limite e paginação** | Padrões sensatos de paginação, filtro e truncamento. O Claude Code corta respostas de ferramenta em 25 mil tokens por padrão |
| **Erros que ensinam** | Diga o que corrigir e dê um exemplo de entrada válida, em vez de um código ou um stack trace |
| **Descrição para um novato** | Escreva como para um colega recém-contratado: formatos, termos e regras implícitas. Use nomes de parâmetro sem ambiguidade (`id_cliente`, não `cliente`) |

> **Revisando o exemplo 03 com esses princípios**
>
> - `consultar_pedido` devolve `{ Numero, Produto, Situacao, DiasDesdeEntrega }`: bom, campos legíveis e poucos.
> - A mensagem de erro "O campo 'numero' é obrigatório." ensina a corrigir. Melhoraria com um exemplo: "use só dígitos, como 1001".
> - `buscar_politicas` devolve no máximo 3 trechos: bom para o orçamento. Um parâmetro `quantos` com padrão 3 deixaria o agente pedir mais só quando precisar.
{: .tip }

### Exemplos (few-shot)

Exemplos continuam sendo uma das formas mais eficazes de mostrar o comportamento esperado. A recomendação é usar **poucos exemplos diversos e canônicos**, em vez de uma longa lista de regras para casos extremos. Para um modelo, um bom exemplo vale mais que vários parágrafos de explicação.

## Seleção e recuperação: o que colocar e quando

Há duas estratégias, e a maioria dos sistemas usa as duas.

### Recuperar antes (pré-inferência)

O sistema busca os dados **antes** de chamar o modelo e os coloca no contexto. É o RAG clássico: embedding da pergunta, busca vetorial, trechos no prompt.

- **A favor:** rápido, previsível, uma única chamada.
- **Contra:** você decide o que é relevante antes de saber do que o modelo vai precisar. Se a busca erra, o modelo não tem como corrigir.

### Recuperar quando precisar (just-in-time)

O agente mantém só **referências leves** (caminhos de arquivo, consultas salvas, links) e usa ferramentas para carregar os dados no momento em que precisa.

O exemplo da Anthropic é o Claude Code analisando um banco grande: em vez de carregar tabelas inteiras, ele escreve consultas específicas, guarda os resultados e usa comandos como `head` e `tail` para olhar só o necessário.

- **A favor:** o contexto só recebe o que é usado. O agente pode refinar a busca.
- **Contra:** mais lento, mais chamadas, e pode desperdiçar contexto se o agente seguir pistas falsas.

### Revelação progressiva

Metadados já são informação. Um arquivo `test_utils.py` numa pasta `tests` sugere outro propósito que um arquivo de mesmo nome em `src/core_logic`. Tamanho sugere complexidade, nome sugere propósito, data sugere relevância. O agente descobre o contexto em camadas, como uma pessoa navegando por pastas, em vez de ler tudo de uma vez.

### A estratégia híbrida

Carregue de início o que é sempre útil e deixe o agente explorar o resto. O Claude Code faz isso: lê os arquivos `CLAUDE.md` no começo e usa busca por nome e por conteúdo (glob e grep) sob demanda. A Anthropic sugere que domínios mais estáveis, como jurídico e financeiro, combinam bem com essa abordagem.

| Situação | Estratégia |
|---|---|
| Base pequena e estável (as políticas do exemplo 03) | Pré-recuperação, ou até tudo no prompt com cache |
| Base grande, perguntas variadas | Ferramenta de busca, o modelo decide quando usar (exemplo 04) |
| Dados estruturados e grandes (banco, logs) | Just-in-time com consultas específicas |
| Regras sempre válidas + detalhes variáveis | Híbrida: regras no sistema, detalhes por ferramenta |

> **Faça a coisa mais simples que funcione**
>
> É a orientação final do artigo. Comece pela estratégia mais simples e só adicione complexidade quando os evals mostrarem necessidade.
{: .tip }

## Experimento

> **Para fazer no laboratório**
>
> 1. No exemplo 03, as políticas somam poucos milhares de tokens. Crie uma variação que coloca **todas** elas no prompt de sistema, com cache, e remove a ferramenta `buscar_politicas`.
> 2. Rode os 30 casos de eval nas duas versões e compare acerto, tokens e latência.
> 3. Depois, multiplique as políticas por 50 (copie com variações) e repita. Em que tamanho a versão "tudo no prompt" começa a perder?
{: .tip }

## Verificação de conhecimento

<p class="pergunta">1. Seu agente tem as ferramentas <code>buscar_cliente</code>, <code>buscar_cliente_por_cpf</code>, <code>obter_cliente</code> e <code>consultar_dados_cliente</code>. Ele escolhe a errada com frequência. O que fazer?</p>
<details markdown="1"><summary>Ver resposta</summary>
Consolidar. São quatro ferramentas sobrepostas para a mesma intenção. Troque por uma só, `clientes_buscar`, com parâmetros opcionais (nome, CPF, ID) e uma descrição que diga quando usar cada um. Menos ferramentas também significa menos tokens em toda chamada.
</details>

<p class="pergunta">2. Por que um prompt de sistema com 40 regras do tipo "se o cliente disser X, responda Y" tende a falhar?</p>
<details markdown="1"><summary>Ver resposta</summary>
Está "baixo demais": é lógica codificada em texto. Quebra no primeiro caso que as regras não previram, é difícil de manter e gasta contexto. Substitua por princípios e critérios, e use alguns exemplos canônicos para mostrar o comportamento.
</details>

<p class="pergunta">3. Um agente de suporte precisa responder sobre 2 mil artigos de uma base de conhecimento e também sobre o pedido do cliente. Que estratégia de recuperação você usaria?</p>
<details markdown="1"><summary>Ver resposta</summary>
Híbrida. Os dados do cliente e do pedido atual são sempre úteis e pequenos: carregue no início (pré-recuperação). Os 2 mil artigos não cabem bem e quase todos são irrelevantes para cada pergunta: exponha uma ferramenta de busca e deixe o agente buscar quando precisar.
</details>

<p class="pergunta">4. Uma ferramenta devolve o registro completo do cliente, com 80 campos, a cada chamada. O que muda?</p>
<details markdown="1"><summary>Ver resposta</summary>
Devolva só os campos úteis para a tarefa, com nomes legíveis, e ofereça um formato "detalhado" opcional. Cada chamada gasta contexto e acumula no histórico, e campos irrelevantes viram distratores.
</details>

## Resumo

- Context engineering é a curadoria de tudo o que entra na janela, a cada chamada.
- O desempenho cai gradualmente com o tamanho da entrada, mesmo em tarefas simples.
- Prompt de sistema na altitude certa: princípios específicos, não regras codificadas nem conselhos vagos.
- Poucas ferramentas, sem sobreposição, com retornos enxutos e erros que ensinam.
- Recupere antes o que é sempre útil e deixe o agente buscar o resto.

## Referências

- Anthropic. [Effective context engineering for AI agents](https://www.anthropic.com/engineering/effective-context-engineering-for-ai-agents).
- Anthropic. [Writing effective tools for AI agents](https://www.anthropic.com/engineering/writing-tools-for-agents).
- Hong, Troynikov e Huber (2025). [Context Rot: How Increasing Input Tokens Impacts LLM Performance](https://research.trychroma.com/context-rot). Chroma. Código em [chroma-core/context-rot](https://github.com/chroma-core/context-rot).
- Liu et al. (2024). [Lost in the Middle](https://aclanthology.org/2024.tacl-1.9/). TACL.
