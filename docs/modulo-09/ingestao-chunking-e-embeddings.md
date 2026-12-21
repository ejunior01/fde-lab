---
title: Ingestão, chunking e embeddings
description: De onde vem o RAG, como preparar documentos, as estratégias de chunking e o que é um embedding, com exemplos em .NET.
modulo: "Módulo 09 · RAG"
modulo_url: /modulo-09/
unidade: Unidade 1 de 4
atualizado: 2026-12-20
---

Um sistema de RAG tem duas fases. A **indexação** acontece antes e de vez em quando: ler os documentos, cortá-los em trechos e indexá-los. A **consulta** acontece a cada pergunta: buscar os trechos certos e entregá-los ao modelo. Esta unidade cobre a indexação.

```
INDEXAÇÃO (offline)                         CONSULTA (a cada pergunta)
documentos                                  pergunta
  → extrair texto                             → buscar (lexical + semântica)
  → limpar e estruturar                       → fundir e reordenar
  → cortar em trechos (chunking)              → montar o contexto
  → gerar embeddings + índice lexical         → gerar a resposta com citações
  → guardar com metadados
```

## De onde vem a ideia

O termo vem do artigo de Lewis et al. (Facebook AI Research, University College London e New York University), apresentado na NeurIPS 2020. O problema que ele ataca continua atual:

- Modelos guardam conhecimento nos parâmetros (**memória paramétrica**), mas não conseguem atualizá-lo facilmente, não mostram de onde tiraram uma informação e podem alucinar.
- Juntar o modelo a uma **memória não paramétrica**, um índice de documentos consultado na hora, permite revisar e ampliar o conhecimento diretamente, e inspecionar o que foi usado.

No artigo original, o buscador e o gerador eram treinados juntos. Hoje, o padrão é mais simples: um buscador independente entrega trechos, e uma LLM pronta gera a resposta. A ideia central é a mesma.

> **RAG ou ajuste fino?**
>
> Ajuste fino muda *como* o modelo responde (estilo, formato, tarefa). RAG muda *o que* ele sabe na hora de responder. Para conhecimento do cliente, que muda e precisa de fonte, RAG quase sempre é a escolha certa.
{: .tip }

## Ingestão: o problema mais subestimado

A qualidade do RAG é limitada pela qualidade do texto extraído. Erros aqui nenhum modelo corrige depois.

| Fonte | Armadilha | O que fazer |
|---|---|---|
| PDF com texto | Colunas, cabeçalhos e rodapés misturados no meio do texto | Extrator que respeite o layout. Remover cabeçalhos e rodapés repetidos |
| PDF escaneado | Não há texto, só imagem | OCR, ou um modelo multimodal para transcrever |
| Tabelas | Viram uma sopa de números sem relação | Converter cada linha em frase ou em Markdown com cabeçalho |
| Word, HTML | Estrutura (títulos, listas) se perde | Converter para Markdown, mantendo os títulos |
| Banco de dados | Dados estruturados não são documento | Muitas vezes, uma ferramenta de consulta é melhor que RAG |
| Base que muda | Trechos antigos continuam no índice | Versão e data por documento. Reindexar o que mudou e apagar o que saiu |

Guarde **metadados** com cada trecho: documento de origem, título da seção, data, versão, permissões. Eles servem para filtrar (só políticas vigentes, só o que o usuário pode ver), para citar e para depurar.

> **Permissões são parte da ingestão**
>
> Se o cliente tem documentos que só alguns usuários podem ver, a regra de acesso precisa estar no índice e ser aplicada **na busca**. Filtrar depois da geração é tarde: o modelo já leu o trecho.
{: .warning }

## Chunking: como cortar

Os trechos são a unidade de busca e de contexto. Cortes ruins produzem trechos que não fazem sentido sozinhos ou que misturam assuntos.

| Estratégia | Como | A favor | Contra |
|---|---|---|---|
| **Tamanho fixo com sobreposição** | Blocos de N tokens, com uma faixa repetida entre blocos vizinhos | Simples, previsível | Corta no meio de frases e ideias |
| **Por estrutura** | Por título, seção, parágrafo | Cada trecho é uma unidade de sentido | Seções muito longas ou muito curtas |
| **Recursivo** | Tenta cortar por seção; se ficar grande, por parágrafo; depois por frase | Bom equilíbrio | Um pouco mais de código |
| **Semântico** | Corta onde o assunto muda, medindo a similaridade entre frases vizinhas | Trechos coesos | Caro e mais difícil de depurar |
| **Pai e filho** | Busca com trechos pequenos e precisos, mas entrega ao modelo o trecho maior que os contém | Precisão na busca e contexto na resposta | Dois níveis de índice |

O `BuscaBm25.DePasta` do exemplo 03 usa chunking **por estrutura**: cada seção `##` vira um trecho. Funciona bem porque as políticas foram escritas com uma regra por seção.

### Quanto deve medir um trecho

Não há número mágico. Algumas referências:

- No estudo de Contextual Retrieval da Anthropic, os trechos tinham por volta de **800 tokens**.
- Trechos pequenos (100 a 300 tokens) são precisos, mas perdem contexto.
- Trechos grandes (1.000 tokens ou mais) têm contexto, mas diluem o sinal e gastam mais janela.

Meça com os seus documentos e as suas perguntas, como na [unidade 3]({{ '/modulo-09/citacoes-avaliacao-e-falhas/' | relative_url }}).

### O problema do trecho sem contexto

Imagine o trecho: "A receita da empresa cresceu 3% em relação ao trimestre anterior." Qual empresa? Qual trimestre? Sozinho, ele não responde a pergunta "Quanto a ACME cresceu no 2º trimestre de 2023?", e uma busca pode nem encontrá-lo. É o problema que a técnica de *Contextual Retrieval*, da [unidade 2]({{ '/modulo-09/busca-hibrida-e-reranking/' | relative_url }}#contextual-retrieval), resolve.

## Embeddings

Um **modelo de embedding** recebe um texto e devolve um vetor de números (centenas ou milhares de dimensões) que representa o significado. Textos com sentidos parecidos ficam com vetores próximos, mesmo sem palavras em comum.

É a mesma ideia da tabela de embeddings da [unidade 1 do módulo 01]({{ '/modulo-01/como-funciona-uma-llm/' | relative_url }}#2-embeddings), mas para o texto inteiro, e com um modelo treinado especificamente para isso.

### Similaridade de cosseno

A proximidade entre dois vetores costuma ser medida pelo cosseno do ângulo entre eles:

```
cosseno(a, b) = (a · b) / (|a| × |b|)

 1  → mesma direção (sentido muito parecido)
 0  → sem relação
-1  → direções opostas (raro em embeddings de texto)
```

Se os vetores já vêm normalizados (comprimento 1), o cosseno é o próprio produto escalar, que é mais barato de calcular.

### Escolhendo um modelo de embedding

| Critério | O que olhar |
|---|---|
| **Idioma** | Desempenho em português. Muitos modelos são treinados majoritariamente em inglês |
| **Domínio** | Existem modelos especializados (código, jurídico, finanças) |
| **Dimensões** | Mais dimensões ocupam mais espaço e memória. Valores comuns: 384, 768, 1024, 1536 |
| **Contexto máximo** | O trecho inteiro precisa caber |
| **Consulta x documento** | Alguns modelos pedem para indicar se o texto é uma pergunta ou um documento, e acertam mais assim |
| **Custo e hospedagem** | API paga por token ou modelo aberto rodando localmente |

> **Regras que não podem ser quebradas**
>
> - Pergunta e documentos precisam ser vetorizados **pelo mesmo modelo**.
> - Trocou de modelo ou de dimensão? **Reindexe tudo.** Vetores de modelos diferentes não são comparáveis.
{: .warning }

### Embeddings em .NET

O `Microsoft.Extensions.AI` define a interface `IEmbeddingGenerator<string, Embedding<float>>`, que vários provedores implementam. Com um modelo local via Ollama:

```csharp
using Microsoft.Extensions.AI;
using OllamaSharp;

IEmbeddingGenerator<string, Embedding<float>> gerador =
    new OllamaApiClient(new Uri("http://localhost:11434"), "nomic-embed-text");

var vetores = await gerador.GenerateAsync(["Trocas por tamanho em até 30 dias", "Prazo de entrega na capital"]);
var pergunta = (await gerador.GenerateAsync(["Posso trocar a camiseta que ficou pequena?"]))[0];

foreach (var (v, i) in vetores.Select((v, i) => (v, i)))
    Console.WriteLine($"trecho {i}: {Cosseno(pergunta.Vector.Span, v.Vector.Span):F3}");

static float Cosseno(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
{
    float ab = 0, aa = 0, bb = 0;
    for (int i = 0; i < a.Length; i++) { ab += a[i] * b[i]; aa += a[i] * a[i]; bb += b[i] * b[i]; }
    return ab / (MathF.Sqrt(aa) * MathF.Sqrt(bb));
}
```

A pergunta sobre "camiseta que ficou pequena" deve ficar mais perto do trecho sobre trocas por tamanho, embora não compartilhe palavras com ele. É o que o BM25 do exemplo 03 não consegue fazer.

### Onde o embedding falha

Busca semântica é ruim com **termos exatos**: códigos de produto, números de pedido, nomes de arquivo, mensagens de erro, siglas. "Erro 0x80070005" e "Erro 0x80070057" podem virar vetores quase iguais. É por isso que a próxima unidade combina embeddings com busca lexical.

## Verificação de conhecimento

<p class="pergunta">1. Você trocou o modelo de embedding por um melhor, mas só para as perguntas novas, mantendo o índice antigo. A busca piorou muito. Por quê?</p>
<details markdown="1"><summary>Ver resposta</summary>
Vetores de modelos diferentes vivem em espaços diferentes e não são comparáveis. A pergunta (modelo novo) e os documentos (modelo antigo) precisam usar o mesmo modelo. Trocar de modelo exige reindexar tudo.
</details>

<p class="pergunta">2. Um manual em PDF tem uma tabela de preços. Os usuários perguntam o preço de itens específicos e o RAG erra. Onde você investigaria primeiro?</p>
<details markdown="1"><summary>Ver resposta</summary>
Na ingestão. Tabelas extraídas de PDF costumam virar texto sem estrutura, e o trecho perde a ligação entre item e preço. Converta cada linha em uma frase ("Item X custa R$ Y") ou numa tabela Markdown com cabeçalho, e confira o texto extraído antes de culpar a busca.
</details>

<p class="pergunta">3. Quando o chunking por estrutura (por seção) funciona mal?</p>
<details markdown="1"><summary>Ver resposta</summary>
Quando as seções são muito desiguais: seções enormes diluem o sinal e estouram o tamanho, e seções minúsculas não têm contexto. Também falha em documentos sem estrutura (atas, transcrições). Nesses casos, use chunking recursivo, que corta seções grandes em parágrafos e frases.
</details>

<p class="pergunta">4. Por que guardar data e versão em cada trecho?</p>
<details markdown="1"><summary>Ver resposta</summary>
Para filtrar só o que está vigente, apagar ou reindexar o que mudou, citar a fonte com precisão e depurar respostas erradas. Sem isso, uma política antiga pode continuar respondendo depois de revogada.
</details>

## Resumo

- RAG junta a memória do modelo a um índice de documentos consultado na hora.
- A ingestão limita tudo: extraia bem, preserve a estrutura, guarde metadados e permissões.
- Corte por estrutura quando os documentos ajudam. Use chunking recursivo quando não ajudam.
- Embeddings capturam significado, mas falham com termos exatos.
- Mesmo modelo para perguntas e documentos. Trocou de modelo, reindexe.

## Referências

- Lewis et al. (2020). [Retrieval-Augmented Generation for Knowledge-Intensive NLP Tasks](https://arxiv.org/abs/2005.11401). NeurIPS 2020.
- Anthropic. [Introducing Contextual Retrieval](https://www.anthropic.com/engineering/contextual-retrieval).
- Microsoft Learn. [Microsoft.Extensions.AI](https://learn.microsoft.com/dotnet/core/extensions/artificial-intelligence): `IChatClient` e `IEmbeddingGenerator`.
