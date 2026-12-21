---
title: Vector stores, busca híbrida e reranking
description: Índices vetoriais no PostgreSQL com pgvector, busca híbrida com Reciprocal Rank Fusion, reranking e a técnica de Contextual Retrieval da Anthropic.
modulo: "Módulo 09 · RAG"
modulo_url: /modulo-09/
unidade: Unidade 2 de 4
atualizado: 2026-12-20
---

A busca é a etapa que mais decide a qualidade de um RAG: se o trecho certo não chega ao modelo, a resposta certa não sai. Esta unidade monta uma busca de produção em camadas, cada uma corrigindo uma fraqueza da anterior.

```
pergunta
  ├─ busca lexical (BM25 / full-text)  ── bom com termos exatos
  ├─ busca semântica (embeddings)      ── bom com sinônimos e paráfrases
  └─ fusão (RRF)                        → top 50 a 150
        └─ reranking                    → top 5 a 20 → modelo
```

## Vector stores

Um *vector store* guarda vetores e responde "quais são os K vetores mais próximos deste?". Comparar a pergunta com todos os vetores (busca exata) dá resultado perfeito, mas fica lento com milhões de trechos. Por isso existem **índices aproximados**, que trocam um pouco de *recall* por muita velocidade.

### Opções

| Tipo | Exemplos | Quando faz sentido |
|---|---|---|
| Extensão do banco que você já usa | **pgvector** (PostgreSQL), Azure SQL, MongoDB Atlas | Você já tem o banco. Dados e vetores juntos, com transações e filtros em SQL |
| Banco vetorial dedicado | Qdrant, Weaviate, Milvus, Pinecone, Chroma | Volume muito grande ou recursos específicos de busca |
| Motor de busca | Elasticsearch, OpenSearch, Azure AI Search | Já usa para busca textual e quer híbrida nativa |
| Em memória | Uma lista e um laço | Protótipos e bases pequenas |

> **Comece pelo banco que você já tem**
>
> Para a maioria dos clientes, PostgreSQL com pgvector resolve. Os trechos ficam ao lado dos dados de negócio, os filtros de permissão são SQL comum e não há outro serviço para operar.
{: .tip }

### Índices no pgvector: HNSW e IVFFlat

| | HNSW | IVFFlat |
|---|---|---|
| Ideia | Grafo em camadas: navega de vizinho em vizinho até o mais próximo | Agrupa os vetores em listas e só procura nas listas mais próximas da pergunta |
| Velocidade x recall | Melhor equilíbrio | Inferior |
| Construção | Mais lenta, usa mais memória | Mais rápida, menor |
| Tabela vazia | Pode ser criado antes dos dados | Precisa dos dados antes, porque calcula os grupos a partir deles |
| Dados novos | Entram sem reconstruir | Pedem reconstrução para manter o recall |
| Ajuste na consulta | `hnsw.ef_search` (padrão 40): maior = mais recall, mais lento | `ivfflat.probes` |

O HNSW é o padrão recomendado. Use IVFFlat só quando o tempo de construção ou a memória forem um problema real.

## Busca lexical: BM25 e full-text

A busca por palavras é o que o `BuscaBm25` do exemplo 03 faz. Ela é ótima exatamente onde os embeddings falham: códigos, números, siglas, nomes próprios e termos técnicos.

O BM25 dá uma nota maior quando:

- o termo da pergunta aparece no trecho, com retorno decrescente se aparece muitas vezes;
- o termo é **raro** na base (aparecer "garantia" num único trecho vale mais que aparecer "de" em todos);
- o trecho é curto (o mesmo termo num trecho curto pesa mais).

> **O full-text do PostgreSQL não é BM25**
>
> O `ts_rank_cd` do PostgreSQL usa outra fórmula, mais simples. Para uma fusão por posição (RRF, a seguir) isso importa pouco, porque só a ordem conta. Se precisar de BM25 de verdade no Postgres, existem extensões específicas.
{: .note }

## Busca híbrida com Reciprocal Rank Fusion

Combinar as duas buscas parece fácil: somar as notas. O problema é que as notas estão em escalas diferentes (um cosseno entre 0 e 1, um BM25 que pode passar de 20), e normalizá-las é frágil.

A **Reciprocal Rank Fusion** (Cormack, Clarke e Büttcher, SIGIR 2009) ignora as notas e usa só a **posição** de cada trecho em cada lista:

```
RRF(trecho) = Σ  1 / (k + posição na lista)       com k = 60
              listas
```

| Trecho | Posição semântica | Posição lexical | RRF |
|---|---|---|---|
| A | 1 | — | 1/61 = 0,01639 |
| B | 3 | 2 | 1/63 + 1/62 = 0,03200 |
| C | — | 1 | 1/61 = 0,01639 |

O trecho B, que aparece bem nas duas listas, vence os que só aparecem em uma. O `k = 60` vem do artigo original e funciona bem sem ajuste: ele suaviza a diferença entre as primeiras posições.

### No PostgreSQL

Este script foi testado com PostgreSQL 16 e pgvector 0.6:

```sql
CREATE EXTENSION IF NOT EXISTS vector;

CREATE TABLE trechos (
    id        bigserial PRIMARY KEY,
    arquivo   text NOT NULL,
    titulo    text NOT NULL,
    texto     text NOT NULL,
    contexto  text,                -- Contextual Retrieval (abaixo)
    embedding vector(1024),        -- a dimensão do seu modelo
    busca     tsvector GENERATED ALWAYS AS (
                to_tsvector('portuguese', coalesce(contexto, '') || ' ' || titulo || ' ' || texto)) STORED
);
CREATE INDEX ON trechos USING hnsw (embedding vector_cosine_ops);
CREATE INDEX ON trechos USING gin (busca);

-- $1 = pergunta em texto, $2 = embedding da pergunta
WITH semantica AS (
    SELECT id, row_number() OVER (ORDER BY embedding <=> $2) AS pos
    FROM trechos
    ORDER BY embedding <=> $2
    LIMIT 50
),
lexica AS (
    SELECT id, row_number() OVER (ORDER BY ts_rank_cd(busca, consulta) DESC) AS pos
    FROM trechos, websearch_to_tsquery('portuguese', $1) AS consulta
    WHERE busca @@ consulta
    ORDER BY ts_rank_cd(busca, consulta) DESC
    LIMIT 50
)
SELECT t.id, t.arquivo, t.titulo, t.texto,
       coalesce(1.0 / (60 + s.pos), 0) + coalesce(1.0 / (60 + l.pos), 0) AS rrf
FROM semantica s
FULL OUTER JOIN lexica l USING (id)
JOIN trechos t USING (id)
ORDER BY rrf DESC
LIMIT 20;
```

Detalhes que importam:

- `<=>` é a **distância** de cosseno (menor é mais perto), por isso o `ORDER BY` é crescente.
- `'portuguese'` aplica *stemming* em português: "boletos" e "boleto" viram o mesmo termo. Para ignorar acentos, combine com a extensão `unaccent`.
- O `FULL OUTER JOIN` mantém trechos que só uma das buscas encontrou.
- Filtros de permissão e vigência entram no `WHERE` das **duas** CTEs.

No teste, a pergunta "erro PAG-4021" trouxe o trecho do boleto em primeiro, puxado pela busca lexical, que encontrou o código exato.

### Em C#, para qualquer fonte

```csharp
static List<(T Item, double Nota)> Rrf<T>(IEnumerable<IReadOnlyList<T>> listas, int k = 60) where T : notnull =>
    listas
        .SelectMany(lista => lista.Select((item, i) => (item, nota: 1.0 / (k + i + 1))))
        .GroupBy(x => x.item)
        .Select(g => (g.Key, g.Sum(x => x.nota)))
        .OrderByDescending(x => x.Item2)
        .ToList();
```

## Reranking

A busca inicial usa modelos rápidos que vetorizam pergunta e trecho **separadamente** (*bi-encoders*): os vetores dos trechos são calculados uma vez e reaproveitados. É rápido, mas o modelo nunca vê a pergunta e o trecho juntos.

Um **reranker** (*cross-encoder*) recebe a pergunta e cada trecho **juntos** e dá uma nota de relevância. É bem mais preciso e bem mais caro, por isso só se aplica aos melhores candidatos da busca inicial.

| Etapa | Modelo | Processa | Quantos trechos |
|---|---|---|---|
| Busca inicial | Bi-encoder + BM25 | Pergunta e trechos separados | Milhares a milhões → 50 a 150 |
| Reranking | Cross-encoder | Pergunta + trecho juntos | 50 a 150 → 5 a 20 |

Opções: rerankers por API (Cohere, Voyage), modelos abertos, ou a própria LLM dando notas (mais caro e mais lento, mas sem outro fornecedor).

## Contextual Retrieval

É a técnica publicada pela Anthropic para o problema do [trecho sem contexto]({{ '/modulo-09/ingestao-chunking-e-embeddings/' | relative_url }}#o-problema-do-trecho-sem-contexto).

### Como funciona

Na indexação, para **cada trecho**, um modelo barato recebe o documento inteiro e o trecho, e escreve um contexto curto que situa o trecho no documento. Esse contexto, normalmente de 50 a 100 tokens, é colocado **antes** do trecho, tanto no embedding (*Contextual Embeddings*) quanto no índice lexical (*Contextual BM25*).

```
Antes:   "A receita da empresa cresceu 3% em relação ao trimestre anterior."
Depois:  "Este trecho é do relatório da ACME sobre o 2º trimestre de 2023; a receita
          do trimestre anterior foi de US$ 314 milhões. A receita da empresa cresceu 3%
          em relação ao trimestre anterior."
```

### Resultados

A Anthropic mediu a taxa de falha de recuperação (a proporção de casos em que o trecho certo **não** estava entre os 20 primeiros):

| Configuração | Falha | Redução |
|---|---|---|
| Embeddings comuns | 5,7% | — |
| Contextual Embeddings | 3,7% | 35% |
| Contextual Embeddings + Contextual BM25 | 2,9% | 49% |
| Os dois + reranking | 1,9% | **67%** |

No experimento, o reranking pegava os 150 primeiros trechos e reduzia a 20. Os autores testaram entregar 5, 10 e 20 trechos ao modelo, e 20 foi o melhor, com a ressalva de que mais trechos podem distrair, então o número certo depende do caso.

### Custo

Gerar o contexto para cada trecho parece caro, mas o documento é o mesmo para todos os trechos dele. Com **prompt caching** ([módulo 01]({{ '/modulo-01/janela-de-contexto-preco-e-cache/' | relative_url }}#prompt-caching)), o documento é processado uma vez e lido do cache nas chamadas seguintes. A Anthropic estimou cerca de **US$ 1,02 por milhão de tokens de documento**, pago uma única vez na indexação.

O desenho da chamada segue a regra do cache: estático primeiro, dinâmico por último.

```
system:   [documento inteiro]   ← cache_control aqui (igual para todos os trechos)
user:     [o trecho]  + "Escreva um contexto curto que situe este trecho no
                         documento, para melhorar a busca. Responda só com o contexto."
```

Os autores também relatam o que **não** funcionou bem: acrescentar resumos genéricos do documento trouxe ganhos muito pequenos, e indexar por resumos teve desempenho ruim.

## Outras técnicas da consulta

| Técnica | Ideia | Quando usar |
|---|---|---|
| Reescrever a pergunta | O modelo transforma "e o reembolso?" em "prazo de reembolso de devolução" usando o histórico | Conversas com várias mensagens |
| Várias consultas | Gerar 3 a 5 variações da pergunta e fundir os resultados com RRF | Perguntas ambíguas ou amplas |
| Filtros por metadados | Restringir por documento, data, categoria ou permissão antes de buscar | Sempre que houver metadados úteis |
| Busca pelo agente | Expor a busca como ferramenta e deixar o modelo refinar | Perguntas que pedem mais de uma busca |

## Experimento

> **Para fazer no laboratório**
>
> 1. Rode o script SQL num PostgreSQL com pgvector e carregue as políticas do exemplo 03, com embeddings de um modelo local (Ollama).
> 2. Troque o `BuscaBm25` por uma classe que chama a consulta híbrida.
> 3. Rode `dotnet run -- eval-busca` com: só lexical, só semântica e híbrida. Qual teve o melhor recall@3?
> 4. Crie 5 perguntas novas sem nenhuma palavra em comum com as políticas (por exemplo, "a camiseta ficou apertada") e repita.
{: .tip }

## Verificação de conhecimento

<p class="pergunta">1. Por que não somar diretamente a nota do BM25 com o cosseno?</p>
<details markdown="1"><summary>Ver resposta</summary>
Estão em escalas diferentes: o cosseno vai de -1 a 1, e o BM25 não tem teto fixo e varia com a base. Uma soma direta deixa uma das buscas dominar. A RRF usa só as posições, que são comparáveis entre listas.
</details>

<p class="pergunta">2. Um cliente tem 40 mil trechos e quer resposta em menos de 1 segundo. Você aplicaria o reranker a todos os trechos?</p>
<details markdown="1"><summary>Ver resposta</summary>
Não. O reranker processa pergunta e trecho juntos, um par por vez, e é caro. Use a busca híbrida para chegar a 50 a 150 candidatos e aplique o reranker só a eles.
</details>

<p class="pergunta">3. Na técnica de Contextual Retrieval, por que o prompt caching torna o custo viável?</p>
<details markdown="1"><summary>Ver resposta</summary>
Todos os trechos de um documento usam o mesmo documento como contexto. Colocando o documento no início do prompt, com cache, ele é processado uma vez e lido do cache, a 0,1 vez o preço, nas chamadas de cada trecho. Só o trecho e o contexto gerado são pagos a preço cheio.
</details>

<p class="pergunta">4. Você criou um índice IVFFlat numa tabela vazia e depois carregou os dados. A busca está ruim. Por quê?</p>
<details markdown="1"><summary>Ver resposta</summary>
O IVFFlat calcula os grupos (listas) a partir dos dados existentes na hora de criar o índice. Numa tabela vazia, os grupos não representam os dados. Recrie o índice depois de carregar, ou use HNSW, que funciona bem com dados inseridos depois.
</details>

## Resumo

- Comece pelo banco que você já tem: PostgreSQL com pgvector e índice HNSW.
- Busca lexical acerta termos exatos. Busca semântica acerta sinônimos. Use as duas.
- Combine as listas com RRF (k = 60), que usa só posições.
- O reranker é preciso e caro: aplique só aos melhores candidatos.
- Contextual Retrieval reduziu as falhas de recuperação em até 67% nos testes da Anthropic, com custo baixo graças ao cache.

## Referências

- Anthropic. [Introducing Contextual Retrieval](https://www.anthropic.com/engineering/contextual-retrieval).
- Cormack, Clarke e Büttcher (2009). [Reciprocal Rank Fusion outperforms Condorcet and individual Rank Learning Methods](https://plg.uwaterloo.ca/~gvcormac/cormacksigir09-rrf.pdf). University of Waterloo e Google. SIGIR 2009.
- [pgvector](https://github.com/pgvector/pgvector). Extensão de vetores para PostgreSQL.
- PostgreSQL. [Full Text Search](https://www.postgresql.org/docs/current/textsearch.html).
- Neon. [Optimize pgvector search](https://neon.com/docs/ai/ai-vector-search-optimization). HNSW, IVFFlat e ajustes de consulta.
