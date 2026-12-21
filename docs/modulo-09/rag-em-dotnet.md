---
title: RAG de ponta a ponta em .NET
description: Um RAG completo em .NET com embeddings multilíngues rodando na máquina (ONNX), PostgreSQL como índice textual e vetorial, busca híbrida com RRF, citações verificadas e a medição honesta de quando os embeddings ajudam.
modulo: "Módulo 09 · RAG"
modulo_url: /modulo-09/
unidade: Unidade 4 de 4
atualizado: 2026-12-20
---

As unidades anteriores explicaram as peças e testaram cada uma isoladamente. Esta junta tudo num programa que roda: o [exemplo 11](https://github.com/ejunior01/fde-lab/tree/main/11-rag-dotnet). Ele não precisa de chave de API nem de serviço pago, e roda no CI do repositório contra um PostgreSQL de verdade.

```
documentos ─> seções ─> "documento > título. texto" ─> embedding (e5, local) ─┐
                                                                               ├─> PostgreSQL: tsvector + vector(384)
pergunta ──────────────────────────────> "query: ..." ─> embedding ────────────┘        │
                                                                                         v
                                        lexical (full-text) + vetorial (HNSW) ─> RRF ─> fontes numeradas ─> modelo ─> citações conferidas
```

## Embeddings na máquina

O modelo é o **multilingual-e5-small** (384 dimensões), na versão quantizada em ONNX (118 MB), que entende português sem nenhum serviço externo. Três detalhes que só aparecem implementando:

| Detalhe | Por quê |
|---|---|
| **Numeração do vocabulário** | O tokenizador é SentencePiece, mas o modelo foi treinado com a numeração do XLM-RoBERTa: IDs deslocados em 1, com `<s>`=0, `<pad>`=1, `</s>`=2 e `<unk>`=3. Sem o deslocamento, o código roda e os vetores saem errados, sem nenhum erro |
| **Prefixos** | O e5 foi treinado com `query: ` para perguntas e `passage: ` para documentos. Sem eles, a qualidade cai |
| **Média e normalização** | O vetor final é a média dos vetores dos tokens, normalizada; aí o cosseno vira produto escalar |

```csharp
public long[] Tokenizar(string texto)
{
    var ids = _tokenizador.EncodeToIds(texto).Take(MaxTokens - 2).Select(id => id == 0 ? 3L : id + 1L);
    return [0L, .. ids, 2L];
}
```

Como saber se está certo? Comparando com a implementação de referência. O teste confere que os IDs são idênticos aos da biblioteca `tokenizers` do Hugging Face e que o vetor bate com o do ONNX Runtime em Python até a sexta casa decimal.

> **Modelo é código**
>
> Um arquivo de modelo roda na sua máquina. O exemplo baixa o modelo na primeira execução e só o carrega se o SHA-256 conferir com o valor fixado no código, o mesmo cuidado de um pacote com versão fixa.
{: .warning }

A classe implementa `IEmbeddingGenerator` (Microsoft.Extensions.AI): trocar por embeddings de um provedor (OpenAI, Voyage, Ollama) não muda o resto do código.

## Ingestão

- **Uma seção por trecho.** As políticas são Markdown com seções `##`: cada seção é um assunto, então é o chunk natural.
- **Contexto antes do texto.** O que vira embedding é "Trocas e devoluções > Arrependimento. O cliente pode devolver...". É uma versão barata do Contextual Retrieval da [unidade 2]({{ '/modulo-09/busca-hibrida-e-reranking/' | relative_url }}): um trecho como "O prazo conta a partir da entrega" sozinho não diz de que prazo fala.

## O banco

```sql
CREATE TABLE trechos (
    id        serial PRIMARY KEY,
    arquivo   text NOT NULL, documento text NOT NULL, titulo text NOT NULL, texto text NOT NULL,
    embedding vector(384) NOT NULL,
    tsv tsvector GENERATED ALWAYS AS (
        setweight(to_tsvector('portuguese', titulo), 'A') || setweight(to_tsvector('portuguese', texto), 'B')) STORED
);
CREATE INDEX ON trechos USING hnsw (embedding vector_cosine_ops);
CREATE INDEX ON trechos USING gin (tsv);
```

O `tsvector` é gerado pelo banco, com o dicionário português (que reduz "devolver" e "devolução" à mesma raiz) e título com peso maior que o corpo.

### Duas armadilhas da busca textual

1. **`plainto_tsquery` exige todos os termos (E).** Uma pergunta em linguagem natural quase nunca tem todas as palavras no mesmo trecho. O exemplo troca o E por OU: `replace(plainto_tsquery('portuguese', $1)::text, '&', '|')`.
2. **Cast com `::` no `FROM` não funciona.** `FROM trechos, replace(...)::tsquery q` é erro de sintaxe; dentro do `FROM` é preciso `CAST(... AS tsquery)`. Foi o primeiro erro que o teste pegou.

A busca híbrida é o RRF da unidade 2, inteiro em SQL: duas listas de 20, cada trecho ganha `1/(60 + posição)` em cada lista em que aparece, e soma.

## O que a medição mostrou

Dois conjuntos de perguntas, recall@3:

| Conjunto | Lexical | Vetorial | Híbrida |
|---|---|---|---|
| 20 casos do exemplo 03 (documento certo) | 100% | 100% | 100% |
| 18 paráfrases (seção certa) | 28% | 61% | 61% |

As paráfrases foram escritas de propósito sem as palavras dos documentos: "a encomenda sumiu no caminho" para a seção "Atraso ou extravio", "pagando por transferência instantânea tem abatimento?" para "Desconto no Pix".

Leitura:

- **Perguntas com as palavras dos documentos não diferenciam os métodos.** Um eval feito só com elas diria que embeddings são desnecessários. É o eval de um lado só que o [módulo 08]({{ '/modulo-08/evals-e-deploy/' | relative_url }}) alerta.
- **Nas paráfrases, os embeddings mais que dobram o acerto.** É para isso que eles servem.
- **A híbrida não superou a vetorial aqui**, porque a busca textual quase não acha nada nessas perguntas. Num corpus com códigos de erro, nomes de produto e números, a balança inverte.
- **61% ainda é pouco.** As falhas são de vizinhança: "a calça ficou apertada" trouxe "Produtos que não aceitam troca" em vez de "Troca por tamanho ou cor". O modelo pequeno comprime as similaridades (todas entre 0,83 e 0,86). Os próximos passos: um modelo maior, um reranker e Contextual Retrieval gerado por LLM.

> **Limites a partir da medição**
>
> O teste exige no mínimo 55% nas paráfrases e que a vetorial supere a lexical. O número vem da primeira medição, com uma folga para diferenças do ONNX Runtime entre plataformas. Ajustar o sistema até passar nos casos de teste seria otimizar para o eval, não para o usuário.
{: .note }

## Citações verificadas

O prompt numera as fontes e as marca como dado:

```
<fonte id="1" secao="trocas.md > Arrependimento">
O cliente pode devolver qualquer produto em até 7 dias corridos após a entrega...
</fonte>
```

E a resposta passa por uma verificação que não precisa de outro modelo:

| Resposta | Resultado |
|---|---|
| "Você tem 7 dias [1]." | Aceita |
| "...e o reembolso sai em 2 dias [5]." com 3 fontes | Recusada: a fonte 5 não existe, é alucinação |
| "O prazo é de 7 dias." | Recusada: afirmação sem citação |
| "Não sei: as fontes não falam disso." | Aceita |

Isso não prova que a afirmação está na fonte citada (para isso, a API de citações do [Claude]({{ '/modulo-09/citacoes-avaliacao-e-falhas/' | relative_url }}) ou um verificador), mas pega de graça o erro mais grosseiro.

## Verificação de conhecimento

<p class="pergunta">1. O código roda, os vetores saem, mas a busca vetorial está ruim. Os IDs do tokenizador podem ser o problema?</p>
<details markdown="1"><summary>Ver resposta</summary>
Sim. Com o SentencePiece "puro", sem o deslocamento da numeração do XLM-RoBERTa, cada token vira o vetor de outro token, e nada dá erro. Por isso o teste compara os IDs com a implementação de referência antes de qualquer outra coisa.
</details>

<p class="pergunta">2. Num eval com as perguntas do exemplo 03, lexical, vetorial e híbrida acertam 100%. Dá para dispensar os embeddings?</p>
<details markdown="1"><summary>Ver resposta</summary>
Não com esse eval: as perguntas usam as palavras dos documentos, então não testam paráfrase. Com perguntas reformuladas, o lexical cai para 28% e o vetorial fica em 61%. O conjunto de avaliação precisa ter os dois tipos.
</details>

<p class="pergunta">3. Por que trocar o E por OU na consulta textual?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque `plainto_tsquery` exige que todos os termos estejam no trecho. Uma pergunta como "quanto tempo tenho para devolver o fone" quase nunca tem todos os termos juntos, e a busca não acharia nada. Com OU, o `ts_rank_cd` ordena pelos que mais casam.
</details>

## Resumo

- Embeddings multilíngues rodam na máquina com ONNX, conferidos contra a referência e com hash verificado.
- Uma seção por trecho, com documento e título na frente do texto.
- PostgreSQL faz os dois índices; a híbrida é RRF em SQL.
- Medir com paráfrases mostrou o que perguntas fáceis escondiam.
- Citações conferidas pegam fontes inventadas e afirmações sem fonte.

## Referências

- Wang, L. et al. [Multilingual E5 Text Embeddings](https://arxiv.org/abs/2402.05672). 2024.
- [Xenova/multilingual-e5-small](https://huggingface.co/Xenova/multilingual-e5-small) (ONNX).
- PostgreSQL. [Full Text Search](https://www.postgresql.org/docs/current/textsearch.html).
- [pgvector](https://github.com/pgvector/pgvector).
- Microsoft. [Microsoft.ML.Tokenizers](https://learn.microsoft.com/dotnet/api/microsoft.ml.tokenizers).
- Código: [exemplo 11](https://github.com/ejunior01/fde-lab/tree/main/11-rag-dotnet).
