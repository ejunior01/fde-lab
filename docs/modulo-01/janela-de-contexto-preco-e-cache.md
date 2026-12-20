---
title: Janela de contexto, preço e cache
description: O que conta na janela de contexto, por que contexto demais piora a resposta, como o preço é calculado e como o prompt caching funciona por dentro.
modulo: "Módulo 01 · LLMs"
modulo_url: /modulo-01/
unidade: Unidade 2 de 3
atualizado: 2026-12-20
---

Três assuntos decidem boa parte da qualidade e do custo de um sistema com LLM: o tamanho e o uso da janela de contexto, o preço por token e o cache de prompt. Eles estão ligados pela mesma origem: a attention, que compara cada token com todos os anteriores.

> **Os números desta página**
>
> Preços, limites e regras de cache são da documentação da Anthropic em dezembro de 2026. Eles mudam: confira os links em [Referências](#referências) antes de usar em produção.
{: .important }

## Janela de contexto: o que conta

A janela de contexto é tudo o que o modelo enxerga numa chamada. Não existe memória fora dela: no [exemplo 03](https://github.com/ejunior01/fde-lab/tree/main/03-agente-dotnet), o histórico inteiro vai em toda requisição.

Pela documentação da Anthropic, entram na conta:

- o prompt de sistema;
- todas as mensagens, incluindo resultados de ferramentas, imagens e documentos;
- as definições das ferramentas;
- a saída do turno, incluindo os tokens de raciocínio (*thinking*).

O cache muda quanto você paga por esses tokens, mas não muda o fato de que eles ocupam a janela.

> **Ferramentas ocupam espaço sempre**
>
> Nome, descrição e schema de cada ferramenta vão em toda chamada, mesmo quando o modelo não usa nenhuma. No [exemplo 05](https://github.com/ejunior01/fde-lab/tree/main/05-workflow-maf), cada especialista carrega as ferramentas de handoff além das próprias.
{: .note }

### Tamanho e o que acontece quando estoura

A maioria dos modelos Claude atuais tem janela de 1 milhão de tokens. Os 200 mil valem para modelos mais antigos.

| Situação | Resultado |
|---|---|
| A entrada sozinha passa da janela | Erro 400, `prompt is too long`, em qualquer modelo |
| Entrada + `max_tokens` passa da janela (Claude 4.5 ou mais novo) | A requisição é aceita. Se a geração bater no limite, `stop_reason` vem como `model_context_window_exceeded` |
| A geração atinge `max_tokens` | `stop_reason` vem como `max_tokens` e a resposta fica cortada |

O `Agente.cs` do laboratório trata `max_tokens`, mas não `model_context_window_exceeded`. Vale incluir.

### Por que existe um limite

No `Bloco.Forward` do mini-GPT, `q * k.Transposta()` gera uma matriz T × T. O custo dessa parte cresce com o quadrado do contexto: dobrar o contexto quadruplica a conta. Somam-se a isso a memória para guardar K e V de cada token (veja [KV cache](#por-dentro-o-kv-cache)) e o fato de que os modelos são treinados majoritariamente com sequências mais curtas que o máximo.

## Por que mais contexto não é melhor

Caber na janela não significa ser bem usado.

### Context rot

A documentação da Anthropic avisa que acurácia e recall caem conforme o número de tokens aumenta, e que escolher o que entra no contexto importa tanto quanto o espaço disponível. No artigo sobre context engineering, a empresa compara o fenômeno à memória de trabalho humana: o modelo tem um "orçamento de atenção" que se gasta com contexto demais. A queda é mais suave em alguns modelos, mas aparece em todos, e por isso o contexto deve ser tratado como um recurso finito, com retorno decrescente.

A consequência é a definição que guia o módulo 03: bom context engineering é encontrar o **menor conjunto de tokens de alto sinal** que maximize a chance do resultado desejado.

### Perdido no meio

O estudo de referência é *Lost in the Middle* (Liu et al., Stanford, Berkeley e Samaya AI, publicado na TACL em 2024). Em tarefas de perguntas sobre vários documentos e de recuperação de pares chave-valor, o desempenho foi melhor quando a informação relevante estava no **começo** ou no **fim** do contexto, e caiu bastante quando estava no **meio**, inclusive em modelos feitos para contexto longo. Os autores chamam isso de viés de primazia e de recência.

### O que fazer com isso

- **RAG:** poucos trechos bons costumam ganhar de muitos trechos médios. O `Buscar(consulta, quantos: 3)` do exemplo 03 vai nessa direção.
- **Instruções críticas:** no prompt de sistema (início) ou perto da pergunta (fim), nunca no meio de um documento colado.
- **Resultados antigos de ferramentas:** viram ruído. A API tem um recurso para limpá-los em fluxos com agentes (*context editing*) e outro para resumir a conversa antiga no servidor (*compaction*).

## Como o preço é calculado

Cobra-se por milhão de tokens (MTok), com preços diferentes para entrada e saída.

| Modelo | Entrada / MTok | Saída / MTok |
|---|---|---|
| Claude Opus 5.5 | US$ 4 | US$ 20 |
| Claude Sonnet 5.5 | US$ 2 | US$ 10 |
| Claude Haiku 5.5, prompt até 100 mil tokens | US$ 0,10 | US$ 0,50 |
| Claude Haiku 5.5, prompt acima de 100 mil tokens | US$ 0,50 | US$ 2,50 |

### Por que a saída custa mais

A entrada é processada de uma vez, em paralelo (a fase de *prefill*). A saída sai um token por vez, e cada token exige uma passada completa pelo modelo: é o `for` do `Gerar` no mini-GPT. Mais passadas, mais tempo de GPU por token.

### Três detalhes que mudam a conta

1. **Faixa de preço do Haiku 5.5:** o tamanho do prompt inclui leituras e escritas de cache. Uma conversa que passa de 100 mil tokens custa 5 vezes mais por token, de uma vez.
2. **Batch API:** 50% de desconto em entrada e saída, para processamento assíncrono. Bom para evals e processamento em lote, não para chat.
3. **Tokenizer:** o Claude 4.7 e os modelos posteriores usam um tokenizer novo, que gera cerca de 30% mais tokens para o mesmo texto. Estimativas feitas com modelos antigos ficam baixas. Use a API de contagem de tokens.

### A armadilha do agente

Como a API é stateless, a volta *k* reenvia tudo das voltas anteriores. Se cada volta acrescenta *m* tokens, depois de *n* voltas a entrada total é aproximadamente:

```
m + 2m + 3m + ... + n·m  =  m · n(n+1)/2  ≈  m·n²/2
```

O custo de entrada cresce com o **quadrado** do número de voltas. Um agente que dá 20 voltas paga cerca de 4 vezes mais que um que dá 10, não 2 vezes. É por isso que limitar as voltas (`MaxVoltas = 8` no exemplo 03) e usar cache são decisões de custo, não só de robustez.

## Por dentro: o KV cache

Volte ao `Gerar` do mini-GPT: a cada token novo, ele chama `modelo.Forward(janela)` na janela inteira e recalcula Q, K e V de todos os tokens anteriores. Esse trabalho é desperdiçado: como a attention é causal, o K e o V do token *i* dependem só dos tokens de 0 a *i*, que não mudam quando um token novo chega no fim.

Servidores de inferência guardam o K e o V já calculados de cada token e, a cada passo, calculam só os do token novo. Isso é o **KV cache**.

Essa memória é grande e cresce com o contexto. O artigo do vLLM (Kwon et al., UC Berkeley, SOSP 2023) mostrou que sistemas da época desperdiçavam boa parte dela com fragmentação. A solução, chamada *PagedAttention*, divide o KV cache em blocos de tamanho fixo, como a paginação de memória virtual de um sistema operacional, e permite compartilhar blocos entre requisições. Com isso, a vazão de modelos populares subiu de 2 a 4 vezes, com a mesma latência.

> **Conta de memória**
>
> Por token, o KV cache ocupa `2 × camadas × heads de K/V × dimensão por head × bytes por número`. A [unidade 3]({{ '/modulo-01/tipos-de-llms-e-modelos-locais/' | relative_url }}) faz essa conta para um modelo real.
{: .tip }

## Prompt caching

O prompt caching leva a ideia além de uma única resposta: a API guarda o processamento de um prefixo do prompt e o reaproveita em requisições seguintes. Isso reduz o custo e o tempo até o primeiro token, sem mudar a resposta gerada.

A Anthropic não documenta a implementação interna, mas a causalidade explica a regra principal: **só um prefixo idêntico pode ser reaproveitado**, porque mudar um token muda o K e o V de todos os que vêm depois dele.

### Regras

| Regra | Detalhe |
|---|---|
| Ordem do prefixo | `tools` → `system` → `messages` |
| Acerto | Conteúdo 100% idêntico até o bloco marcado com `cache_control`, inclusive |
| Modo automático | Um `cache_control` no topo da requisição. O sistema põe o marcador no último bloco cacheável e o avança conforme a conversa cresce |
| Modo explícito | `cache_control` em blocos específicos, até 4 marcadores por requisição, sem custo próprio |
| Tamanho mínimo | 512 tokens nos modelos atuais (Opus 5.5, Sonnet 5.5, Haiku 5.5). Abaixo disso, não há cache nem erro |
| Tempo de vida | 5 minutos por padrão, renovado a cada uso. Opcional: 1 hora |
| Busca para trás | Se o marcador não acerta, o sistema volta até 20 blocos procurando uma entrada gravada antes |
| Isolamento | Por organização e, na API da Anthropic, também por workspace |

**Onde pôr o marcador:** no último bloco que não muda entre requisições. Se um bloco muda toda vez (um horário, a mensagem nova, dados da requisição), o marcador vai no bloco estático anterior. Um marcador em bloco que muda nunca acerta.

### O que invalida o cache

As mudanças se propagam para baixo na ordem do prefixo:

- **Mudar as ferramentas** (nome, descrição ou parâmetros) invalida tudo.
- **Mudar o prompt de sistema** (ou ligar e desligar busca na web, citações ou o modo de velocidade) invalida sistema e mensagens.
- **Mudar `tool_choice`, imagens, a configuração de raciocínio ou o `effort`** afeta o cache das mensagens.
- **Ordem não determinística de chaves JSON** no input de `tool_use` também quebra o cache. A documentação cita Swift e Go. Em C#, serializar um `Dictionary` em ordem diferente causa o mesmo problema.

### Preço

| Modelo | Base | Escrita (5 min) | Escrita (1 h) | Leitura |
|---|---|---|---|---|
| Opus 5.5 | US$ 4 | US$ 5 | US$ 8 | US$ 0,20 |
| Sonnet 5.5 | US$ 2 | US$ 2,50 | US$ 4 | US$ 0,10 |
| Haiku 5.5 (até 100 mil) | US$ 0,10 | US$ 0,125 | US$ 0,20 | US$ 0,01 |

Em múltiplos do preço base: escrita a 1,25× (5 min) ou 2× (1 h). A leitura é 0,1× na maioria dos modelos, mas Opus 5.5 e Sonnet 5.5 leem a 0,05×. Os multiplicadores se somam ao desconto da Batch API.

### Ponto de equilíbrio

Por token do prefixo, no Sonnet 5.5:

| Cenário | Sem cache | Com cache | Vale a pena? |
|---|---|---|---|
| 5 min, 1 reuso | 1 + 1 = **2,00** | 1,25 + 0,05 = **1,30** | Sim, já no primeiro reuso |
| 1 h, 1 reuso | **2,00** | 2,00 + 0,05 = **2,05** | Não |
| 1 h, 2 reusos | **3,00** | 2,00 + 0,05 + 0,05 = **2,10** | Sim |

### Exemplo com números

Um agente no Sonnet 5.5 com 20 mil tokens fixos (ferramentas, sistema e políticas) faz 10 chamadas em menos de 5 minutos, cada uma com 1 mil tokens novos. Só entrada:

| | Cálculo | Custo |
|---|---|---|
| Sem cache | 10 × 21.000 tokens × US$ 2/MTok | **US$ 0,420** |
| Com cache, 1ª chamada | 20.000 × US$ 2,50 + 1.000 × US$ 2 (por MTok) | US$ 0,052 |
| Com cache, 9 seguintes | 9 × (20.000 × US$ 0,10 + 1.000 × US$ 2) | US$ 0,036 |
| **Com cache, total** | | **US$ 0,088** (79% a menos) |

### Como conferir

O campo `usage` da resposta traz:

| Campo | Significado |
|---|---|
| `cache_creation_input_tokens` | Tokens gravados no cache nesta chamada |
| `cache_read_input_tokens` | Tokens lidos do cache |
| `input_tokens` | Só os tokens **sem** cache, depois do último marcador |

A entrada total é a soma dos três.

> **Bug no laboratório**
>
> O `ClaudeClient` do exemplo 03 soma só `input_tokens`. Com cache ligado, ele subestima o total. Corrigir isso faz parte do experimento abaixo.
{: .warning }

### Como desenhar o prompt para o cache

```
[ferramentas]          estáticas  ← mudar invalida tudo
[sistema]              estático   ← marcador aqui
[histórico]            cresce     ← o modo automático acompanha
[mensagem nova]        muda       ← data, ID do cliente, contexto do turno
```

1. **Estático primeiro, dinâmico por último.** "Hoje é sexta, 20/12" vai na mensagem do usuário, nunca no sistema.
2. **Ferramentas fixas na conversa.** Ligar e desligar ferramentas por turno joga o cache fora.
3. **Multiagente tem um prefixo por agente.** No exemplo 05, cada especialista tem ferramentas e instruções próprias, então trocar de especialista custa uma escrita.
4. **WhatsApp:** conversa parada por mais de 5 minutos perde o cache. O de 1 hora só compensa se o prefixo for reusado pelo menos duas vezes dentro dela.

## Experimento

> **Para fazer no laboratório**
>
> 1. No exemplo 03, ligue o cache automático no `ClaudeClient` (`"cache_control": {"type": "ephemeral"}` no corpo).
> 2. Some os três campos de `usage` e registre também o tempo até a resposta.
> 3. Rode `dotnet run -- eval` duas vezes, sem e com cache, e compare custo e latência.
> 4. Bônus: coloque a data atual no prompt de sistema e veja o cache parar de acertar.
{: .tip }

## Verificação de conhecimento

<p class="pergunta">1. O prompt de sistema do seu agente tem a linha "Data de hoje: 20/12/2026 18:30". O que acontece com o cache, e como resolver?</p>
<details markdown="1"><summary>Ver resposta</summary>
O sistema muda a cada minuto, então o cache de sistema e de mensagens nunca acerta: você paga escrita (1,25×) em toda chamada, mais caro que sem cache. Tire a data do sistema e coloque na mensagem do usuário, depois do último marcador. Se a precisão de minuto não importa, use só a data, que muda uma vez por dia.
</details>

<p class="pergunta">2. Um prefixo com cache de 1 hora é reaproveitado uma única vez. Valeu a pena?</p>
<details markdown="1"><summary>Ver resposta</summary>
Não. Sem cache, as duas chamadas custam 2,0 (em múltiplos do preço base). Com cache de 1 hora, custam 2,0 da escrita mais 0,05 da leitura: 2,05. Com o cache de 5 minutos, o mesmo cenário custaria 1,30. O de 1 hora só compensa com dois reusos ou mais.
</details>

<p class="pergunta">3. Por que um RAG que devolve 20 trechos pode responder pior que um que devolve 3, mesmo cabendo tudo na janela?</p>
<details markdown="1"><summary>Ver resposta</summary>
Por context rot e pelo efeito "perdido no meio": mais tokens diluem a atenção, e o trecho certo pode cair no meio do contexto, onde os modelos usam pior a informação. Trechos irrelevantes também competem com o certo e podem levar a respostas erradas. Além disso, 20 trechos custam mais tokens em toda chamada.
</details>

<p class="pergunta">4. Um agente dá 30 voltas, acrescentando 2 mil tokens por volta. Aproximadamente quantos tokens de entrada ele consome no total, sem cache?</p>
<details markdown="1"><summary>Ver resposta</summary>
m · n(n+1)/2 = 2.000 × 30 × 31 / 2 = 930.000 tokens, quase 1 milhão, contra 60 mil se cada volta enviasse só o que é novo. No Sonnet 5.5, são cerca de US$ 1,86 só de entrada, numa única tarefa.
</details>

## Resumo

- A janela inclui sistema, mensagens, ferramentas e a própria resposta. O cache muda o custo, não o espaço.
- Mais contexto não significa resposta melhor: há context rot e o efeito "perdido no meio".
- A saída custa mais que a entrada porque é gerada token a token.
- Em agentes, o custo de entrada cresce com o quadrado do número de voltas.
- O prompt caching reaproveita prefixos idênticos. O de 5 minutos se paga no primeiro reuso.
- Desenhe o prompt com o estático primeiro e o dinâmico por último.

## Referências

- Anthropic. [Context windows](https://platform.claude.com/docs/en/build-with-claude/context-windows). O que conta na janela, limites e gerenciamento de contexto.
- Anthropic. [Prompt caching](https://platform.claude.com/docs/en/build-with-claude/prompt-caching). Regras, preços, invalidação e campos de uso.
- Anthropic. [Pricing](https://platform.claude.com/docs/en/about-claude/pricing). Preços por modelo, Batch API e tokenizer.
- Anthropic. [Effective context engineering for AI agents](https://www.anthropic.com/engineering/effective-context-engineering-for-ai-agents). Context rot e orçamento de atenção.
- Liu et al. (2024). [Lost in the Middle: How Language Models Use Long Contexts](https://aclanthology.org/2024.tacl-1.9/). Stanford, UC Berkeley e Samaya AI. TACL, v. 12.
- Kwon et al. (2023). [Efficient Memory Management for Large Language Model Serving with PagedAttention](https://arxiv.org/abs/2309.06180). UC Berkeley. SOSP 2023.
