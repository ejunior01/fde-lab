---
title: Laboratório
description: Os exemplos de código da trilha, uma pasta por exemplo.
permalink: /laboratorio/
atualizado: 2026-12-20
---

Todos os exemplos estão no [repositório fde-lab](https://github.com/ejunior01/fde-lab). Rode cada comando dentro da pasta do exemplo.

| Pasta | O que é | Requisito | Comando |
|---|---|---|---|
| [01-mini-llm-csharp](https://github.com/ejunior01/fde-lab/tree/main/01-mini-llm-csharp) | Mini-GPT do zero em C# | .NET 8 | `dotnet run -c Release` |
| [02-mini-llm-python](https://github.com/ejunior01/fde-lab/tree/main/02-mini-llm-python) | O mesmo modelo em Python puro | Python 3.10 | `python mini_llm.py` |
| [03-agente-dotnet](https://github.com/ejunior01/fde-lab/tree/main/03-agente-dotnet) | Agente com tool use, RAG e evals | .NET 8 | `dotnet run -- eval-busca` |
| [04-agente-maf](https://github.com/ejunior01/fde-lab/tree/main/04-agente-maf) | O mesmo agente com o Microsoft Agent Framework | .NET 10 | `dotnet run` |
| [05-workflow-maf](https://github.com/ejunior01/fde-lab/tree/main/05-workflow-maf) | Equipe de agentes com handoff | .NET 10 | `dotnet run -- grafo` |
| [06-whatsapp-checkpoints](https://github.com/ejunior01/fde-lab/tree/main/06-whatsapp-checkpoints) | Backend de WhatsApp com checkpoints | .NET 10 | `dotnet run -- 5511999990000` |
| [07-mcp-servidor](https://github.com/ejunior01/fde-lab/tree/main/07-mcp-servidor) | Servidor MCP da loja, com cliente de teste | .NET 10 | `dotnet run -- testar` |
| [08-agente-ts](https://github.com/ejunior01/fde-lab/tree/main/08-agente-ts) | O agente em TypeScript com Vercel AI SDK 7 e Mastra | Node.js 22 | `npm install && npm run testar` |
| [09-observabilidade](https://github.com/ejunior01/fde-lab/tree/main/09-observabilidade) | Traces OpenTelemetry `gen_ai` de um agente MAF | .NET 10 | `dotnet run` |
| [10-segundo-cerebro](https://github.com/ejunior01/fde-lab/tree/main/10-segundo-cerebro) | Segundo cérebro: notas em Markdown, busca e servidor MCP com curadoria | .NET 10 | `dotnet run -- testar` |
| [11-rag-dotnet](https://github.com/ejunior01/fde-lab/tree/main/11-rag-dotnet) | RAG completo em .NET: embeddings locais, PostgreSQL full-text + pgvector, RRF e citações | .NET 10 e PostgreSQL com pgvector | `dotnet run -- testar` |
| [12-agente-voz](https://github.com/ejunior01/fde-lab/tree/main/12-agente-voz) | Agente de voz: Whisper e Piper locais, números, frases em streaming, interrupção e DTMF | .NET 10 (Piper e ffmpeg para o áudio) | `dotnet run -- testar` |
| [13-seguranca](https://github.com/ejunior01/fde-lab/tree/main/13-seguranca) | Ataques contra o agente 03 com um modelo comprometido simulado | .NET 8 | `dotnet run -- testar` |
| [specs/001-orcamento-de-tokens](https://github.com/ejunior01/fde-lab/tree/main/specs/001-orcamento-de-tokens) | Spec de uma funcionalidade do 03 (módulo 07) | .NET 8 | `cd 03-agente-dotnet && dotnet run -- testar-orcamento` |

> **Chave de API**
>
> Os exemplos 03 a 06 (e o modo `agente` do 07) chamam o Claude e precisam da variável `ANTHROPIC_API_KEY`. Os comandos `eval-busca` (03), `grafo` (05) e `testar` (07) funcionam sem ela. Nunca faça commit da chave.
{: .important }

## Como os exemplos se relacionam

- **01 e 02** mostram o que acontece dentro do modelo.
- **03** mostra o que acontece em volta dele: o loop, as ferramentas e a busca.
- **04** troca o código manual pelo framework, com os mesmos evals, para comparar.
- **05** divide o trabalho entre agentes.
- **06** faz a conversa sobreviver entre processos, como num webhook.
- **07** expõe as ferramentas como servidor MCP, para qualquer host usar.

Os exemplos 04, 05 e 06 reaproveitam arquivos do 03, então mantenha as pastas juntas.
