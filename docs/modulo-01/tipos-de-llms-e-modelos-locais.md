---
title: Tipos de LLMs, principais modelos e modelos locais
description: Do modelo base ao assistente, modelos de raciocínio, densos e MoE, pesos abertos, o panorama de dezembro de 2026, quantização e como rodar um modelo local em .NET.
modulo: "Módulo 01 · LLMs"
modulo_url: /modulo-01/
unidade: Unidade 3 de 3
atualizado: 2026-12-20
---

"LLM" cobre modelos muito diferentes entre si. Eles variam em como foram treinados, em como gastam processamento, em quem controla os pesos e em onde podem rodar. Esta unidade organiza essas diferenças em eixos, mostra o panorama atual e termina com um modelo rodando na sua máquina, ligado ao mesmo código de agente do laboratório.

## Eixo 1: do modelo base ao assistente

Na [unidade 1]({{ '/modulo-01/como-funciona-uma-llm/' | relative_url }}), o mini-GPT aprendeu a **continuar texto**. Um modelo assim, só com pré-treino, é chamado de **modelo base**. Dê a ele "Qual a capital da França?" e ele pode responder com outra pergunta, porque em muitos textos da internet uma pergunta é seguida de outra.

Seguir instruções é outro objetivo, e vem de uma segunda fase, o **pós-treino**.

### Ajuste com feedback humano (RLHF)

O trabalho de referência é o InstructGPT (Ouyang et al., OpenAI, 2022). O processo tem três etapas:

1. **Ajuste supervisionado (SFT):** pessoas escrevem respostas exemplares para vários prompts, e o modelo é ajustado para imitá-las.
2. **Modelo de recompensa:** o modelo gera várias respostas para o mesmo prompt, pessoas as ordenam da melhor para a pior, e um segundo modelo aprende a prever essa preferência.
3. **Aprendizado por reforço:** o modelo é ajustado para maximizar a nota do modelo de recompensa.

O resultado mais citado do artigo: nas avaliações humanas, as respostas do InstructGPT de **1,3 bilhão** de parâmetros foram preferidas às do GPT-3 de **175 bilhões**, um modelo 100 vezes maior. Os autores também observaram respostas mais verdadeiras e menos tóxicas.

> **A lição para quem constrói sistemas**
>
> Tamanho não é tudo. Um modelo menor, bem ajustado para a tarefa, pode ser melhor *para aquela tarefa* que um maior genérico. É o mesmo princípio de usar um modelo pequeno na triagem do [exemplo 05](https://github.com/ejunior01/fde-lab/tree/main/05-workflow-maf).
{: .tip }

### Constitutional AI

A Anthropic propôs em 2022 uma alternativa que reduz a dependência de rótulos humanos. A supervisão humana vira uma lista de princípios escritos, a "constituição":

1. **Fase supervisionada:** o modelo responde, critica a própria resposta com base nos princípios, revisa, e é ajustado com as versões revisadas.
2. **Fase de reforço:** um modelo compara pares de respostas segundo os princípios, essas comparações treinam um modelo de preferência, e ele serve de recompensa. Os autores chamam isso de RL a partir de feedback de IA (RLAIF).

Segundo o artigo, isso permite controlar o comportamento do modelo com mais precisão e com muito menos rótulos humanos.

> **Base e instruct no mundo dos pesos abertos**
>
> Muitos modelos de pesos abertos saem em duas versões: a *base*, para quem vai fazer seu próprio ajuste, e a *instruct* (ou *chat*), pronta para conversar. O Mixtral 8x7B, por exemplo, foi lançado assim. Para usar como assistente ou agente, escolha a versão instruct.
{: .note }

## Eixo 2: modelos que "pensam" antes de responder

Um modelo comum gasta um forward por token de resposta. Um **modelo de raciocínio** gasta tokens extras pensando antes de responder: decompõe o problema, testa hipóteses, revisa. É trocar mais processamento na hora do uso (*test-time compute*) por respostas melhores em tarefas difíceis.

A OpenAI popularizou a categoria com o o1, lançado em versão prévia em setembro de 2024. Hoje a maioria dos modelos de ponta tem algum modo de raciocínio.

### Como funciona no Claude

A Anthropic chama isso de *extended thinking*. Nos modelos atuais, o modo recomendado é o **adaptativo**: o próprio modelo decide, a cada requisição, se vai pensar e quanto.

```json
{
  "model": "claude-sonnet-5-5",
  "max_tokens": 16000,
  "thinking": { "type": "adaptive" },
  "output_config": { "effort": "high" }
}
```

- **`effort`** controla a profundidade. Em esforço baixo, o modelo pode pular o raciocínio em perguntas fáceis. O padrão muda de modelo para modelo, então defina explicitamente.
- **O modo antigo** (`"type": "enabled"` com `budget_tokens`) é considerado legado, e a partir do Claude 4.7 a API o recusa com erro 400.

> **Raciocínio custa como saída**
>
> Os tokens de raciocínio são cobrados como **tokens de saída**, os mais caros, e o campo `usage.output_tokens_details.thinking_tokens` mostra quantos foram. Em muitos modelos atuais, o raciocínio dos turnos anteriores também fica no contexto e conta como entrada. Numa pergunta difícil, o raciocínio pode passar do tamanho da resposta. Meça antes de ligar em tudo.
{: .warning }

**Quando usar:** problemas com várias etapas, código, matemática, planejamento e decisões de agente. **Quando evitar:** classificação simples, extração e roteamento, em que a latência e o custo extras não trazem ganho.

## Eixo 3: o que entra e o que sai

- **Só texto:** a forma original.
- **Multimodal na entrada:** imagens, PDFs, áudio e vídeo. Cada um vira tokens e ocupa a janela, como visto na [unidade 2]({{ '/modulo-01/janela-de-contexto-preco-e-cache/' | relative_url }}).
- **Multimodal na saída:** alguns modelos geram imagem ou áudio, em geral com modelos especializados por trás.
- **Modelos de embedding:** não geram texto. Recebem um texto e devolvem um vetor que representa o significado. São a base da busca semântica do módulo 09 (RAG).

## Eixo 4: denso ou mistura de especialistas (MoE)

Num modelo **denso**, todos os parâmetros trabalham em todo token. Num **MoE** (*Mixture of Experts*), a camada feed-forward de cada bloco vira um conjunto de redes menores, os especialistas, e um roteador escolhe poucas delas para cada token.

O exemplo clássico é o Mixtral 8x7B (Mistral AI, 2024): cada camada tem 8 especialistas, e para cada token um roteador escolhe 2, combinando as saídas. Os especialistas escolhidos podem ser diferentes a cada token e a cada camada.

```
Denso:  token → [ feed-forward inteiro ]                      → saída
MoE:    token → roteador → [esp. 3] + [esp. 7]  (6 parados)   → saída
```

A consequência prática separa duas grandezas:

| Grandeza | Denso | MoE |
|---|---|---|
| Parâmetros totais | Todos ativos | Muitos, mas só uma parte por token |
| **Memória** necessária | Proporcional ao total | Proporcional ao **total** (todos os especialistas precisam estar carregados) |
| **Processamento** por token | Proporcional ao total | Proporcional aos parâmetros **ativos** |

Um exemplo atual: o gpt-oss-120b, de pesos abertos da OpenAI, tem cerca de 117 bilhões de parâmetros no total e 5,1 bilhões ativos por token. Ele precisa de memória para os 117 bilhões, mas cada token custa processamento de um modelo de 5 bilhões.

> **Leia "total / ativos" nas fichas técnicas**
>
> Para rodar localmente, quem decide se o modelo **cabe** é o total. Quem decide se ele é **rápido** é o número de ativos.
{: .important }

## Eixo 5: pesos fechados ou abertos

| | Pesos fechados | Pesos abertos |
|---|---|---|
| Exemplos | Claude, GPT, Gemini | Qwen, DeepSeek, Gemma, gpt-oss, Llama, Mistral |
| Acesso | Só por API | Você baixa e roda onde quiser |
| Dados | Saem da sua infraestrutura (com os contratos do provedor) | Ficam com você |
| Custo | Por token | Hardware e operação, fixos |
| Ajuste fino | Limitado ao que o provedor oferece | Total |
| Qualidade de ponta | Em geral, na frente | Diferença menor a cada ano, mas ainda existe |

> **"Pesos abertos" não é "código aberto"**
>
> Liberar os pesos não significa liberar os dados de treino nem o código de treino. Leia a **licença**: Apache 2.0 e MIT permitem uso comercial amplo. Outras, como a Llama Community License, têm condições próprias. Para um cliente, a licença pode decidir a escolha.
{: .warning }

## Principais modelos em dezembro de 2026

> **Este panorama envelhece rápido**
>
> Versões novas saem quase todo mês. Use esta tabela para conhecer as famílias, e confira as páginas oficiais antes de decidir.
{: .important }

### Pesos fechados

| Empresa | Modelos atuais | Observação |
|---|---|---|
| Anthropic | Claude Fable 5.2, Opus 5.5, Sonnet 5.5, Haiku 5.5 | Haiku é o mais barato da linha. O nível Mythos, acima do Opus, não está aberto ao público |
| OpenAI | GPT-6 Sol e Luna; GPT-6.3 Astra (lançado na API em 11/12/2026) | Astra é voltado a tarefas exigentes, como código, análise e pesquisa |
| Google | Gemini 4 (Argon, Carbon, Hydrogen, Neon); Gemini 3.8 Flash | Família 4 lançada entre outubro e novembro de 2026 |

### Pesos abertos

Levantamentos de terceiros de outubro a dezembro de 2026 citam, de forma recorrente:

| Família | Empresa | Licença mais comum | Destaque |
|---|---|---|---|
| Qwen | Alibaba | Apache 2.0 | A maior variedade de tamanhos, de menos de 1B a centenas de bilhões |
| DeepSeek V4 | DeepSeek | MIT | MoE grande, forte em código e raciocínio |
| Gemma 4 | Google DeepMind | Apache 2.0 | Tamanhos pequenos, bons para notebook |
| gpt-oss (20b e 120b) | OpenAI | Apache 2.0 | MoE eficiente: o 20b roda com 16 GB, o 120b numa GPU de 80 GB |
| Llama 4 e Muse | Meta | Licenças próprias | Llama 4 Scout anuncia contexto muito longo |
| Mistral Small 4 e Large 4 | Mistral AI | Apache 2.0 (Small) | Opção europeia |
| Kimi e GLM | Moonshot AI e Z.ai | Variadas | Fortes em agentes e código |

### Como escolher para um cliente

1. **Comece pelo melhor modelo** que o orçamento permite, para saber o teto de qualidade da tarefa.
2. **Escreva evals** com casos reais do cliente, como os 30 casos do laboratório.
3. **Desça de modelo** enquanto os evals continuarem passando. Cada degrau costuma cortar bastante o custo.
4. **Separe por tarefa:** um modelo barato para triagem e extração, um forte para o raciocínio difícil.
5. **Desconfie de rankings genéricos.** O que importa é o desempenho *nos seus casos*.

## Modelos locais

### Por que rodar localmente

| A favor | Contra |
|---|---|
| Os dados não saem da máquina, o que ajuda com LGPD e com clientes regulados | Qualidade abaixo dos modelos de ponta |
| Funciona sem internet | Você opera o hardware, as atualizações e a escala |
| Custo fixo, sem cobrança por token | Vários usuários simultâneos exigem GPU de servidor |
| Ótimo para desenvolvimento e testes | Modelos pequenos erram mais em chamadas de ferramenta |

### Quantização: como um modelo grande cabe numa máquina comum

Os pesos são treinados em 16 bits (2 bytes por número). **Quantizar** é guardá-los com menos bits, por exemplo 4. O modelo fica 3 a 4 vezes menor e mais rápido, com alguma perda de qualidade.

O ecossistema mais usado é o **llama.cpp**, com o formato de arquivo **GGUF**. Os nomes das variantes seguem um padrão:

| Nome | Significado |
|---|---|
| `Q4`, `Q5`, `Q8` | Bits por peso, aproximadamente |
| `_K` | "K-quants": métodos que dão mais precisão às partes mais importantes do modelo |
| `_S`, `_M`, `_L` | Pequeno, médio, grande: quanto da rede recebe precisão extra |
| `F16` | Sem quantização |

Números da própria tabela do llama.cpp para o Llama 3 8B, conforme compilados por terceiros:

| Variante | Tamanho em relação ao F16 | Piora na perplexidade |
|---|---|---|
| Q8_0 | cerca de 53% | quase nenhuma (~0,02%) |
| **Q4_K_M** | **cerca de 31%** | **~3%** |
| Q2_K | menor ainda | ~56%, com erros visíveis |

> **A regra prática**
>
> `Q4_K_M` é o padrão mais usado: um terço do tamanho, com pouca perda. Abaixo de 4 bits, a qualidade cai rápido. Em modelos pequenos, a perda pesa mais, então prefira `Q5_K_M` ou `Q8_0` se couber.
{: .tip }

### Quanta memória é preciso

```
memória ≈ pesos + KV cache + folga (~1 GB)
```

**Pesos:** número de parâmetros × bits por peso ÷ 8. Na tabela do llama.cpp, o Llama 3.1 8B cai de 32,1 GB (32 bits) para cerca de 4,9 GB em Q4_K_M.

**KV cache:** é a parte que as pessoas esquecem, e cresce com o contexto. A fórmula da [unidade 2]({{ '/modulo-01/janela-de-contexto-preco-e-cache/' | relative_url }}#por-dentro-o-kv-cache) aplicada ao Llama 3.1 8B (32 camadas, 8 heads de K/V, dimensão 128 por head, 16 bits):

```
2 × 32 camadas × 8 heads × 128 dimensões × 2 bytes = 131.072 bytes = 128 KiB por token

  8 mil tokens de contexto  →   1 GiB
128 mil tokens de contexto  →  16 GiB
```

| Contexto | Pesos (Q4_K_M) | KV cache | Folga | **Total** |
|---|---|---|---|---|
| 8 mil tokens | 4,9 GB | 1 GB | 1 GB | **~7 GB** |
| 128 mil tokens | 4,9 GB | 16 GB | 1 GB | **~22 GB** |

O mesmo modelo cabe numa placa de 8 GB com contexto curto e precisa de uma de 24 GB com contexto longo. Algumas ferramentas permitem quantizar também o KV cache, reduzindo essa parte.

### Ferramentas

| Ferramenta | Para quê |
|---|---|
| **llama.cpp** | O motor de inferência em C/C++. Roda em CPU, GPU e Apple Silicon |
| **Ollama** | Empacota o llama.cpp: baixa modelos com um comando e expõe uma API HTTP na porta 11434 |
| **LM Studio** | Interface gráfica para testar modelos locais |
| **vLLM** | Servidor de produção para muitos usuários, com o PagedAttention da [unidade 2]({{ '/modulo-01/janela-de-contexto-preco-e-cache/' | relative_url }}#por-dentro-o-kv-cache) |

### Na prática: um agente local em .NET

O pacote **OllamaSharp** implementa o `IChatClient` do Microsoft.Extensions.AI. Como o Microsoft Agent Framework trabalha sobre `IChatClient`, o mesmo código de agente do laboratório roda com um modelo local trocando uma linha.

```bash
ollama pull qwen3:8b          # baixa um modelo com suporte a ferramentas
dotnet add package OllamaSharp
dotnet add package Microsoft.Agents.AI
```

```csharp
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;

// Antes (exemplo 04): new AnthropicClient(...).AsAIAgent(...)
IChatClient local = new OllamaApiClient(new Uri("http://localhost:11434"), "qwen3:8b");

AIAgent agente = new ChatClientAgent(
    local,
    instructions: "Você é o atendente da Loja Aurora. Responda em português.",
    name: "AtendenteLocal",
    tools: [AIFunctionFactory.Create(ConsultarPedido, "consultar_pedido")]);

Console.WriteLine(await agente.RunAsync("Cadê meu pedido 1001?"));
```

> **Experimento**
>
> Rode os 30 casos do exemplo 03 (`dotnet run -- eval`) com um modelo local e com o Claude Haiku 5.5. Compare acerto, tempo por resposta e custo. Observe em quais casos o modelo local erra: em geral, são os que dependem de chamar a ferramenta certa com o argumento certo.
{: .tip }

## Verificação de conhecimento

<p class="pergunta">1. Você baixou um modelo de pesos abertos e ele responde às perguntas com mais perguntas, ou continua o texto em vez de responder. O que provavelmente aconteceu?</p>
<details markdown="1"><summary>Ver resposta</summary>
Você baixou a versão **base**, que só passou pelo pré-treino e continua texto. Para conversar e seguir instruções, use a versão **instruct** (ou *chat*), que passou pelo pós-treino.
</details>

<p class="pergunta">2. Um MoE tem 120 bilhões de parâmetros no total e 5 bilhões ativos. Ele cabe numa GPU de 16 GB em Q4? É rápido?</p>
<details markdown="1"><summary>Ver resposta</summary>
Não cabe: a memória depende do total. Em 4 bits, 120 bilhões de parâmetros ocupam cerca de 60 GB, sem contar o KV cache. Se couber, será rápido, porque cada token processa só 5 bilhões de parâmetros, como um modelo pequeno.
</details>

<p class="pergunta">3. Seu agente local funciona bem com 4 mil tokens de contexto, mas fica sem memória quando você aumenta o contexto para 64 mil. Por quê, se o modelo é o mesmo?</p>
<details markdown="1"><summary>Ver resposta</summary>
O **KV cache** cresce linearmente com o contexto. No Llama 3.1 8B, são 128 KiB por token: 4 mil tokens usam 0,5 GiB, e 64 mil usam 8 GiB, além dos pesos. Reduza o contexto, quantize o KV cache ou use uma GPU com mais memória.
</details>

<p class="pergunta">4. Para um classificador que separa mensagens de WhatsApp em "troca", "entrega" e "pagamento", você ligaria o raciocínio adaptativo com esforço alto?</p>
<details markdown="1"><summary>Ver resposta</summary>
Não. É uma tarefa simples, e o raciocínio é cobrado como saída, a parte mais cara, além de aumentar a latência. Use um modelo barato sem raciocínio, ou com esforço baixo, e confirme com evals de roteamento como os do exemplo 05.
</details>

## Resumo

- Modelo **base** continua texto. Modelo **instruct** segue instruções, graças ao pós-treino (RLHF, Constitutional AI).
- Modelos de **raciocínio** gastam tokens de saída pensando, o que melhora tarefas difíceis e custa mais.
- Em **MoE**, a memória depende do total de parâmetros e a velocidade depende dos ativos.
- **Pesos abertos** dão controle e privacidade. A licença importa tanto quanto a qualidade.
- Para escolher modelo, comece pelo melhor, meça com evals e desça enquanto passar.
- Localmente, a memória é pesos + KV cache + folga. `Q4_K_M` é o ponto de partida padrão.

## Referências

- Ouyang et al. (2022). [Training language models to follow instructions with human feedback](https://arxiv.org/abs/2203.02155). OpenAI. NeurIPS 2022. O artigo do InstructGPT.
- Bai et al. (2022). [Constitutional AI: Harmlessness from AI Feedback](https://www.anthropic.com/research/constitutional-ai-harmlessness-from-ai-feedback). Anthropic.
- Anthropic. [Building with extended thinking](https://platform.claude.com/docs/en/build-with-claude/extended-thinking). Raciocínio adaptativo, esforço e cobrança.
- Anthropic. [Models overview](https://platform.claude.com/docs/en/about-claude/models/overview). Modelos e preços atuais.
- Jiang et al. (2024). [Mixtral of Experts](https://arxiv.org/abs/2401.04088). Mistral AI.
- NVIDIA. [Applying Mixture of Experts in LLM Architectures](https://developer.nvidia.com/blog/applying-mixture-of-experts-in-llm-architectures). Memória e processamento em MoE.
- Hugging Face. [Mixture of Experts Explained](https://huggingface.co/blog/moe).
- OpenAI. [Model release notes](https://help.openai.com/en/articles/9624314-model-release-notes).
- ggml-org. [llama.cpp](https://github.com/ggml-org/llama.cpp). Motor de inferência, formato GGUF e tabelas de quantização.
- Microsoft. [Quickstart: chat com um modelo local](https://learn.microsoft.com/dotnet/ai/quickstarts/chat-local-model) e [IChatClient](https://learn.microsoft.com/dotnet/ai/ichatclient).
- [OllamaSharp](https://github.com/awaescher/OllamaSharp). Cliente .NET para o Ollama, com `IChatClient`.
- Panorama de pesos abertos: levantamentos de [Hugging Face (comunidade)](https://huggingface.co/blog/daya-shankar/open-source-llm-models-to-run-locally), [Sysart](https://sysart.consulting/insights/best-open-weight-llms-2026/) e [Context Studios](https://www.contextstudios.ai/guides/best-open-weight-llms-2026), de outubro a dezembro de 2026.
