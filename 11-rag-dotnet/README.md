# 11 · RAG completo em .NET

Ingestão, embeddings rodando na máquina, PostgreSQL como índice textual e vetorial, busca híbrida com RRF, citações verificadas e avaliação de recuperação. O corpus e os casos são os do exemplo 03, mais 18 perguntas parafraseadas.

## Rodar

Precisa de um PostgreSQL com pgvector:

```bash
docker run -d --name pg-rag -e POSTGRES_PASSWORD=troque-esta-senha -p 5432:5432 pgvector/pgvector:pg16
export RAG_CONEXAO="Host=localhost;Username=postgres;Password=troque-esta-senha;Database=postgres"

dotnet run -- indexar
dotnet run -- buscar "a encomenda sumiu no caminho"
dotnet run -- avaliar
dotnet run -- testar        # 15 checagens; deve terminar com "Tudo certo."
```

Na primeira execução, o modelo de embeddings (multilingual-e5-small quantizado, 118 MB) é baixado do Hugging Face para `~/.cache/fde-lab/` e só é carregado se o SHA-256 conferir. `RAG_MODELO` muda a pasta.

## Arquivos

| Arquivo | Papel |
|---|---|
| `EmbeddingsLocais.cs` | Tokenizador SentencePiece com a numeração do XLM-RoBERTa, ONNX Runtime, média dos tokens e normalização. Implementa `IEmbeddingGenerator`, então dá para trocar por um provedor |
| `Modelo.cs` | Download com verificação de SHA-256 |
| `Ingestao.cs` | Uma seção por trecho, com documento e título na frente do texto que vira embedding |
| `Banco.cs` | Tabela com `tsvector` gerado (português, título com peso maior) e `vector(384)`; índices GIN e HNSW; busca lexical, vetorial e híbrida (RRF, k = 60) em SQL |
| `Citacoes.cs` | Prompt com fontes numeradas e verificação das citações da resposta |
| `Avaliacao.cs` e `Testes.cs` | recall@3 por modo e as checagens |

## Resultados (recall@3)

| Conjunto | Lexical | Vetorial | Híbrida |
|---|---|---|---|
| 20 casos do exemplo 03 (documento certo) | 100% | 100% | 100% |
| 18 paráfrases (seção certa) | 28% | 61% | 61% |

Leitura:

- Perguntas com as palavras dos documentos não diferenciam os métodos: tudo acerta.
- Nas paráfrases ("a encomenda sumiu no caminho" para "Atraso ou extravio"), a busca textual quase não acha nada, e os embeddings mais que dobram o acerto.
- A híbrida não supera a vetorial aqui, porque o lexical quase nunca contribui nessas perguntas. Num corpus com códigos e nomes exatos, é o contrário.
- 61% ainda é pouco. Os próximos passos medidos no módulo 09 são um modelo de embeddings maior, um reranker e Contextual Retrieval completo, gerado por LLM.

A tokenização e os embeddings foram conferidos contra a biblioteca `tokenizers` e o ONNX Runtime em Python: IDs idênticos e vetores iguais até a sexta casa.
