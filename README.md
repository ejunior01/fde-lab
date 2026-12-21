# fde-lab

Exemplos de estudo para FDE (Forward Deployed Engineer): de como uma LLM funciona por dentro até um agente com dados de cliente.

**Material de estudo:** [ejunior01.github.io/fde-lab](https://ejunior01.github.io/fde-lab/), com as explicações de cada módulo (fonte em [`docs/`](docs)).

| Pasta | O que é | Rodar |
|---|---|---|
| [01-mini-llm-csharp](01-mini-llm-csharp) | Mini-GPT do zero em C#, sem bibliotecas | `dotnet run -c Release` |
| [02-mini-llm-python](02-mini-llm-python) | O mesmo modelo em Python puro | `python mini_llm.py` |
| [03-agente-dotnet](03-agente-dotnet) | Agente com tool use, RAG e evals | `dotnet run -- eval-busca` |
| [04-agente-maf](04-agente-maf) | O mesmo agente com Microsoft Agent Framework | `dotnet run` |
| [05-workflow-maf](05-workflow-maf) | Equipe de agentes com handoff (MAF Workflows) | `dotnet run -- grafo` |
| [06-whatsapp-checkpoints](06-whatsapp-checkpoints) | A equipe como backend de WhatsApp, com checkpoints | `dotnet run -- 5511999990000` |
| [07-mcp-servidor](07-mcp-servidor) | Servidor MCP da loja, com cliente de teste | `dotnet run -- testar` |
| [08-agente-ts](08-agente-ts) | O agente em TypeScript com Vercel AI SDK 7 e Mastra | `npm install && npm run testar` |
| [09-observabilidade](09-observabilidade) | Traces OpenTelemetry `gen_ai` de um agente MAF | `dotnet run` |
| [10-segundo-cerebro](10-segundo-cerebro) | Base de conhecimento em Markdown, compartilhada por agentes via MCP | `dotnet run -- testar` |
| [11-rag-dotnet](11-rag-dotnet) | RAG completo: embeddings locais, PostgreSQL full-text + pgvector, RRF, citações | `dotnet run -- testar` |
| [12-agente-voz](12-agente-voz) | Agente de voz com Whisper e Piper locais, frases em streaming e DTMF | `dotnet run -- testar` |
| [13-seguranca](13-seguranca) | Ataques contra o agente 03 com um modelo comprometido simulado | `dotnet run -- testar` |

Rode cada comando dentro da pasta do exemplo. Requisitos: .NET 8 ou mais novo (do 04 em diante, .NET 10) e Python 3.10 ou mais novo.

## Specs

`specs/` guarda especificações (requisitos em EARS, design e tarefas) de funcionalidades feitas com spec-driven development. A primeira é [`001-orcamento-de-tokens`](specs/001-orcamento-de-tokens/), implementada no exemplo 03.
