---
title: Como funciona uma LLM
description: Fundamentos de IA, tokens, embeddings, attention, treino e geração, explicados com um mini-GPT do zero.
modulo: "Módulo 01 · LLMs"
modulo_url: /modulo-01/
unidade: Unidade 1 de 3
atualizado: 2026-12-20
---

Uma LLM é uma função que recebe uma sequência de tokens e devolve, para cada token possível, a probabilidade de ele ser o próximo. Gerar texto é chamar essa função em loop. Esta unidade abre cada etapa, usando o [mini-GPT do laboratório](https://github.com/ejunior01/fde-lab/tree/main/01-mini-llm-csharp) como referência.

## Onde a LLM se encaixa

As áreas se encaixam como camadas, cada uma dentro da anterior:

| Área | Ideia central | Exemplo |
|---|---|---|
| Inteligência artificial | Sistemas que fazem tarefas que pareceriam exigir inteligência | Motor de regras, busca em jogos |
| Aprendizado de máquina (ML) | Em vez de programar a regra, o sistema aprende a regra com dados | Classificador de spam |
| Aprendizado profundo (DL) | ML com redes neurais de muitas camadas | Reconhecimento de imagem |
| Modelo de linguagem | Rede que estima a probabilidade da próxima palavra ou token | Autocompletar do teclado |
| LLM | Modelo de linguagem com bilhões de parâmetros treinado em trilhões de tokens | Claude, GPT, Gemini |

A ideia de prever o próximo símbolo é antiga: Claude Shannon já gerava texto sorteando letras pela frequência no inglês nos anos 1940. O que mudou foi a escala e a arquitetura.

> **A virada conceitual**
>
> Para prever bem o próximo token de qualquer texto, o modelo precisa capturar gramática, fatos, estilo e até raciocínio, porque tudo isso ajuda a prever. A capacidade "inteligente" é um efeito colateral de um objetivo de treino simples.
{: .important }

## 1. Tokenização

O modelo não lê caracteres nem palavras: lê **tokens**, pedaços de texto com um ID numérico. Palavras comuns viram um token. Palavras raras são quebradas em pedaços.

- **Por que não usar palavras?** O vocabulário seria enorme e não teria como lidar com palavras novas.
- **Por que não usar letras?** As sequências ficariam muito longas, e o custo da attention cresce com o quadrado do tamanho (veja a etapa 3).
- **O meio-termo** é o BPE (*Byte Pair Encoding*): começa com bytes e junta repetidamente os pares mais frequentes, até chegar ao tamanho de vocabulário desejado.

No mini-GPT, cada caractere é um token (`Codificar` em `Program.cs`), com um vocabulário de 26 símbolos. Modelos reais usam dezenas ou centenas de milhares de tokens.

> **Consequência prática**
>
> Preço, limite de contexto e limite de saída são medidos em tokens, não em caracteres. Um mesmo texto pode virar quantidades diferentes de tokens em modelos diferentes, e texto em português costuma render mais tokens que o equivalente em inglês. Meça, não estime.
{: .note }

## 2. Embeddings

Cada ID vira um vetor de números, buscado numa tabela (a matriz de embeddings). No mini-GPT, é `_tokens.Buscar(ids)`: uma linha de 24 números por token.

Esses números começam aleatórios e o treino os ajusta. No fim, tokens usados em contextos parecidos ficam com vetores parecidos. É por isso que "gato" acaba perto de "cachorro" no espaço vetorial.

O Transformer, sozinho, não sabe a ordem dos tokens. Por isso se soma a cada vetor um **embedding de posição** (`_posicoes` no mini-GPT). Modelos modernos usam variações como RoPE, que codificam a posição relativa dentro da própria attention.

## 3. Attention

É o mecanismo que deixa cada token usar informação dos anteriores. Para cada token, o modelo calcula três vetores, multiplicando o embedding por três matrizes aprendidas:

| Vetor | Papel | No mini-GPT |
|---|---|---|
| **Q** (query) | O que este token procura | `n * _q` |
| **K** (key) | O que este token oferece | `n * _k` |
| **V** (value) | O que este token entrega se for escolhido | `n * _v` |

O passo a passo:

1. **Comparar:** o produto `Q · Kᵀ` dá uma nota de afinidade entre cada par de tokens. É uma matriz T × T.
2. **Escalar:** divide-se por √d, para os valores não ficarem grandes demais e o softmax não saturar.
3. **Mascarar:** a posição *i* só pode ver as posições de 0 a *i*. Sem isso, o modelo "colaria" a resposta olhando o futuro durante o treino. É o `SoftmaxCausal`.
4. **Normalizar:** o softmax transforma as notas em pesos que somam 1.
5. **Misturar:** cada token recebe a soma dos V dos outros, ponderada por esses pesos.

Exemplo: em "sentei no banco da praça", o token "banco" dá peso alto a "sentei" e "praça", e o vetor dele passa a representar *assento*, não *instituição financeira*.

> **Por que isso importa para custo**
>
> A matriz `Q · Kᵀ` tem T × T entradas. Dobrar o contexto quadruplica essa parte da conta. Essa é a raiz física de janelas de contexto limitadas e caras, assunto da [próxima unidade]({{ '/modulo-01/janela-de-contexto-preco-e-cache/' | relative_url }}).
{: .note }

Modelos reais usam várias attention heads em paralelo (*multi-head attention*): cada uma aprende a prestar atenção em um tipo de relação, como sintaxe, correferência ou posição.

## 4. O bloco Transformer

Um bloco junta attention e uma rede *feed-forward*, com dois detalhes que tornam o treino possível:

```csharp
// Bloco.Forward no mini-GPT
var n = x.Normalizar();
Tensor q = n * _q, k = n * _k, v = n * _v;
var pesos = (q * k.Transposta()).SoftmaxCausal(1 / Math.Sqrt(dim));
x = x + pesos * v * _o;                                  // attention + residual
return x + (x.Normalizar() * _sobe).Relu() * _desce;     // feed-forward + residual
```

- **Conexão residual (`x + ...`):** cada bloco *soma* uma correção ao vetor em vez de substituí-lo. O gradiente flui direto pelas somas, e é por isso que dá para empilhar dezenas de camadas. No laboratório, tire o `x +` e veja o treino piorar.
- **Normalização (RMSNorm):** mantém os vetores numa escala estável entre as camadas.
- **Feed-forward:** depois que a attention junta informação de outros tokens, esta rede processa cada posição sozinha. É onde fica boa parte dos parâmetros, e onde se acredita que fica muito do "conhecimento" do modelo.

O mini-GPT tem 2 blocos. Modelos grandes têm de dezenas a mais de uma centena.

## 5. Da saída à probabilidade

Depois do último bloco, uma matriz final projeta cada vetor no tamanho do vocabulário. O resultado são os **logits**: uma nota por token possível. O softmax transforma as notas em probabilidades.

Só a última linha importa na geração, porque é ela que prevê o token seguinte (`logits.Dados[^vocab.Length..]` no `Gerar`).

## 6. Treino

O treino ajusta os pesos para o modelo errar menos a previsão. Para cada posição do texto, a resposta certa é simplesmente o token seguinte: o alvo é o próprio texto deslocado em 1 (`ids[1..]`).

1. **Forward:** calcula as probabilidades.
2. **Perda (cross-entropy):** `-log(probabilidade dada ao token certo)`. Se o modelo deu 90% ao certo, a perda é 0,1. Se deu 1%, é 4,6.
3. **Backward:** a regra da cadeia calcula quanto cada peso contribuiu para o erro (o `Tensor.Backward` do mini-GPT faz isso à mão).
4. **Otimizador (Adam):** ajusta cada peso um pouco na direção que reduz a perda.

No laboratório, a perda cai de cerca de 3,3 (chute uniforme entre 26 símbolos, ln 26 ≈ 3,26) para 0,3 em 2.000 passos.

> **Aprendeu ou decorou?**
>
> O laboratório guarda 20% das frases fora do treino. Quando o modelo gera uma delas, como "o rato come pão.", é sinal de que aprendeu o padrão sujeito + ação, e não só memorizou as frases vistas.
{: .tip }

Esse é o **pré-treino**. Ele produz um modelo que continua texto, mas não necessariamente segue instruções. A etapa que transforma o modelo em assistente é o pós-treino, assunto da [unidade 3]({{ '/modulo-01/tipos-de-llms-e-modelos-locais/' | relative_url }}).

## 7. Geração

Gerar é um loop: prever, sortear um token, acrescentá-lo ao texto e repetir.

```csharp
while (!fim)
{
    var probs = modelo.Prever(tokens);        // forward completo
    tokens.Add(Sortear(probs, temperatura));  // um token por volta
}
```

A **temperatura** divide os logits antes do softmax:

- **Abaixo de 1:** acentua as diferenças, e o modelo fica mais previsível.
- **Acima de 1:** achata as diferenças, e o modelo fica mais variado e mais propenso a errar.
- **Perto de 0:** equivale a escolher sempre o mais provável (*greedy*).

Outras estratégias de sorteio, como *top-p* e *top-k*, cortam os tokens improváveis antes de sortear.

> **Por que a resposta sai aos poucos**
>
> Cada token exige um forward completo, e o próximo depende do anterior. Por isso a saída é sequencial, sai em streaming e custa mais caro por token que a entrada, que é processada toda de uma vez.
{: .note }

## 8. O que isso muda para quem constrói sistemas

| Propriedade | Consequência |
|---|---|
| Os pesos não mudam durante o uso | O modelo não aprende com suas chamadas. Conhecimento novo entra pelo contexto (RAG) ou por novo treino. |
| A API é stateless | O histórico inteiro vai em toda chamada. Custo e contexto crescem a cada turno. |
| Gera o provável, não o verificado | Alucinação é o comportamento padrão sem dados. Dê fontes e valide a saída. |
| Saída probabilística | Teste unitário com texto fixo não serve. Use evals com critérios. |
| Não executa nada | Em tool use, o modelo devolve um pedido de chamada e o seu código executa. |

## Verificação de conhecimento

<p class="pergunta">1. Por que o mini-GPT precisa de embedding de posição, se a attention já compara todos os tokens?</p>
<details markdown="1"><summary>Ver resposta</summary>
A attention compara pares de tokens, mas a conta é a mesma em qualquer ordem: sem posição, "o gato come" e "come o gato" dariam as mesmas comparações. O embedding de posição injeta a ordem.
</details>

<p class="pergunta">2. Na geração, por que basta olhar a última linha dos logits?</p>
<details markdown="1"><summary>Ver resposta</summary>
Cada linha *i* prevê o token *i + 1*. As linhas anteriores preveem tokens que já existem. Só a última prevê o que ainda não foi escrito.
</details>

<p class="pergunta">3. Um modelo deu 0,5% de probabilidade ao token certo. Qual a perda nessa posição, e o que o treino faz com ela?</p>
<details markdown="1"><summary>Ver resposta</summary>
-ln(0,005) ≈ 5,3, uma perda alta. O backward calcula quanto cada peso contribuiu para essa nota baixa, e o otimizador ajusta os pesos para subir a probabilidade daquele token naquele contexto.
</details>

## Resumo

- Uma LLM prevê o próximo token. Texto é gerado chamando essa previsão em loop.
- O caminho é: tokens → embeddings + posição → blocos de attention e feed-forward → logits → probabilidades.
- A attention compara todos os pares de tokens, e por isso o custo cresce com o quadrado do contexto.
- Pré-treino ensina a continuar texto. Seguir instruções vem do pós-treino.

## Referências

- Vaswani et al. (2017). [Attention Is All You Need](https://arxiv.org/abs/1706.03762). O artigo que introduziu o Transformer.
- Sarah Dean, Cornell University. [Lecture 24: Language Models and Transformers](https://www.cs.cornell.edu/courses/cs3780/2026sp/notes/24-lm_transformer_lecture.pdf), CS 3780, 2026. Da ideia de Shannon ao Transformer.
- Sewoong Oh, University of Washington. [Self-attention and Transformers](https://courses.cs.washington.edu/courses/cse493s/26sp/lectures/lec3.pdf), CSE 493s, 2026.
- Harvard Extension School. [CSCI E-222: Foundations of Large Language Models](https://coursebrowser.dce.harvard.edu/course/foundations-of-large-language-models). Ementa de referência.
- Stanford. [CS25: Transformers United](https://web.stanford.edu/class/cs25/). Palestras gravadas de pesquisadores da área.
