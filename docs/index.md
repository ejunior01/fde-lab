---
title: Trilha de IA para Forward Deployed Engineer
description: Estudo aprofundado de LLMs, agentes e context engineering, com código em C# e Python.
---

# Trilha de IA para Forward Deployed Engineer

Material de estudo sobre como LLMs funcionam por dentro e como construir sistemas com elas: contexto, custo, agentes, RAG e integração com sistemas de clientes. Cada unidade combina explicação, fontes oficiais e acadêmicas, e um experimento no [laboratório]({{ '/laboratorio/' | relative_url }}).

> **Como usar**
>
> Siga os módulos na ordem sugerida. Cada unidade termina com uma **verificação de conhecimento**: tente responder antes de abrir a resposta.
{: .tip }

## Comece por aqui

<div class="cartoes">
  <a class="cartao" href="{{ '/modulo-01/como-funciona-uma-llm/' | relative_url }}"><strong>Como funciona uma LLM</strong><span>Tokens, embeddings, attention e o loop de geração, com um mini-GPT do zero.</span></a>
  <a class="cartao" href="{{ '/modulo-01/janela-de-contexto-preco-e-cache/' | relative_url }}"><strong>Janela de contexto, preço e cache</strong><span>O que conta na janela, por que contexto demais piora e como o cache corta custo.</span></a>
  <a class="cartao" href="{{ '/modulo-01/tipos-de-llms-e-modelos-locais/' | relative_url }}"><strong>Tipos de LLMs e modelos locais</strong><span>Base, instruct, raciocínio, MoE, pesos abertos, quantização e Ollama em .NET.</span></a>
  <a class="cartao" href="{{ '/modulo-03/anatomia-e-selecao-de-contexto/' | relative_url }}"><strong>Context Engineering</strong><span>Selecionar, lembrar, resumir e dividir o contexto de agentes, com orçamento de tokens.</span></a>
  <a class="cartao" href="{{ '/modulo-09/busca-hibrida-e-reranking/' | relative_url }}"><strong>RAG com busca híbrida</strong><span>pgvector, BM25, RRF, reranking, Contextual Retrieval e citações.</span></a>
  <a class="cartao" href="{{ '/modulo-06/servidor-mcp-em-csharp/' | relative_url }}"><strong>Servidor MCP em C#</strong><span>Protocolo 2026-07-28, ferramentas, recursos, prompts e segurança.</span></a>
  <a class="cartao" href="{{ '/modulo-05/anatomia-de-uma-skill/' | relative_url }}"><strong>Rules e Skills</strong><span>AGENTS.md, CLAUDE.md, regras por caminho e Agent Skills com progressive disclosure.</span></a>
  <a class="cartao" href="{{ '/modulo-07/sdd-na-pratica/' | relative_url }}"><strong>Spec-Driven Development</strong><span>Requisitos em EARS, design e tarefas, aplicados ao orçamento de tokens do agente.</span></a>
  <a class="cartao" href="{{ '/modulo-10/' | relative_url }}"><strong>Second Brain</strong><span>Base de conhecimento em Markdown, compartilhada por agentes via MCP, com curadoria.</span></a>
  <a class="cartao" href="{{ '/modulo-02/comparacao-e-escolha/' | relative_url }}"><strong>Harnesses</strong><span>Claude Code, Codex, OpenCode, Copilot, Kiro e Antigravity, lado a lado.</span></a>
  <a class="cartao" href="{{ '/modulo-11/automacoes-seguranca-e-deploy/' | relative_url }}"><strong>OpenClaw e Hermes</strong><span>Agentes pessoais autônomos: gateways, memória, skills que aprendem e o que deu errado em 2026.</span></a>
  <a class="cartao" href="{{ '/modulo-08/microsoft-agent-framework/' | relative_url }}"><strong>Microsoft Agent Framework</strong><span>Agentes, ferramentas, aprovação, workflows e checkpoints, com os problemas reais encontrados.</span></a>
</div>

## Módulos da trilha

A trilha segue a ementa da formação de IA da branas.io, na ordem que faz mais sentido para quem já constrói agentes.

| Ordem | Módulo | Situação |
|---|---|---|
| 1 | [01 · LLMs]({{ '/modulo-01/' | relative_url }}) | <span class="selo ok">3 unidades</span> |
| 2 | [03 · Context Engineering]({{ '/modulo-03/' | relative_url }}) | <span class="selo ok">3 unidades</span> |
| 3 | [09 · RAG]({{ '/modulo-09/' | relative_url }}) | <span class="selo ok">4 unidades</span> e 1 exemplo |
| 4 | [06 · MCP]({{ '/modulo-06/' | relative_url }}) | <span class="selo ok">3 unidades</span> e 1 exemplo |
| 5 | [04 · Rules]({{ '/modulo-04/' | relative_url }}) e [05 · Skills]({{ '/modulo-05/' | relative_url }}) | <span class="selo ok">2 + 2 unidades</span> |
| 6 | [07 · Spec-Driven Development]({{ '/modulo-07/' | relative_url }}) | <span class="selo ok">2 unidades e 1 spec</span> |
| 7 | [08 · Construção de agentes]({{ '/modulo-08/' | relative_url }}) | <span class="selo ok">8 unidades</span> e 10 exemplos |
| 8 | [02 · Harness]({{ '/modulo-02/' | relative_url }}) | <span class="selo ok">2 unidades</span> |
| 9 | [10 · Second Brain]({{ '/modulo-10/' | relative_url }}) | <span class="selo ok">2 unidades e 1 exemplo</span> |
| 10 | [11 · OpenClaw]({{ '/modulo-11/' | relative_url }}) | <span class="selo ok">2 unidades</span> |
| 11 | [12 · Hermes]({{ '/modulo-12/' | relative_url }}) | <span class="selo ok">2 unidades</span> |

> **Por que nessa ordem**
>
> Quase tudo depois do módulo 01 resolve o mesmo problema: colocar o contexto certo numa janela limitada, pagando o mínimo. RAG, MCP, Rules e Skills são formas diferentes de fazer isso, então context engineering vem logo no começo.
{: .note }

## Laboratório

O código fica no mesmo repositório, uma pasta por exemplo. Veja o [laboratório]({{ '/laboratorio/' | relative_url }}).
