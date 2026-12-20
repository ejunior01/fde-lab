# fde-lab

Exemplos de estudo para FDE (Forward Deployed Engineer): de como uma LLM funciona por dentro até um agente com dados de cliente.

| Pasta | O que é | Rodar |
|---|---|---|
| [01-mini-llm-csharp](01-mini-llm-csharp) | Mini-GPT do zero em C#, sem bibliotecas | `dotnet run -c Release` |
| [02-mini-llm-python](02-mini-llm-python) | O mesmo modelo em Python puro | `python mini_llm.py` |
| [03-agente-dotnet](03-agente-dotnet) | Agente com tool use, RAG e evals | `dotnet run -- eval-busca` |
| [04-agente-maf](04-agente-maf) | O mesmo agente com Microsoft Agent Framework | `dotnet run` |
| [05-workflow-maf](05-workflow-maf) | Equipe de agentes com handoff (MAF Workflows) | `dotnet run -- grafo` |

Rode cada comando dentro da pasta do exemplo. Requisitos: .NET 8 ou mais novo (o 04 e o 05 pedem .NET 10) e Python 3.10 ou mais novo.
