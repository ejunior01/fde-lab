---
title: "Módulo 09 · RAG"
description: Retrieval-Augmented Generation de ponta a ponta, da ingestão à avaliação, com busca híbrida em PostgreSQL.
atualizado: 2026-12-20
---

RAG (*Retrieval-Augmented Generation*) é dar ao modelo, na hora da pergunta, os trechos de documentos de que ele precisa para responder. É a forma mais comum de colocar o conhecimento de um cliente dentro de um sistema com LLM, sem treinar modelo nenhum.

O [exemplo 03](https://github.com/ejunior01/fde-lab/tree/main/03-agente-dotnet) já tem um RAG mínimo: corta as políticas por seção e busca com BM25. Este módulo vai do mínimo ao que se usa em produção.

## Objetivos de aprendizagem

- Preparar documentos para busca: extração, limpeza, chunking e metadados.
- Explicar o que é um embedding e escolher um modelo e um índice vetorial.
- Implementar busca híbrida (lexical + semântica) com fusão por posição e reranking.
- Aplicar a técnica de *Contextual Retrieval* da Anthropic.
- Gerar respostas com citações verificáveis.
- Avaliar recuperação e geração separadamente e diagnosticar as falhas típicas.

## Pré-requisitos

- [Anatomia e seleção do contexto]({{ '/modulo-03/anatomia-e-selecao-de-contexto/' | relative_url }}), do módulo 03: quando recuperar antes e quando deixar o agente buscar.
- Noções de SQL ajudam na unidade 2.

## Unidades

<div class="cartoes">
  <a class="cartao" href="{{ '/modulo-09/ingestao-chunking-e-embeddings/' | relative_url }}"><strong>1. Ingestão, chunking e embeddings</strong><span>Preparar os dados, cortar bem e transformar texto em vetores.</span></a>
  <a class="cartao" href="{{ '/modulo-09/busca-hibrida-e-reranking/' | relative_url }}"><strong>2. Vector stores, busca híbrida e reranking</strong><span>pgvector, BM25, RRF, reranking e Contextual Retrieval.</span></a>
  <a class="cartao" href="{{ '/modulo-09/citacoes-avaliacao-e-falhas/' | relative_url }}"><strong>3. Citações, avaliação e falhas</strong><span>Gerar com fontes, medir cada etapa e os 7 pontos de falha.</span></a>
  <a class="cartao" href="{{ '/modulo-09/rag-em-dotnet/' | relative_url }}"><strong>4. RAG de ponta a ponta em .NET</strong><span>Embeddings locais, PostgreSQL full-text e pgvector, RRF, citações e a medição com paráfrases.</span></a>
</div>

> **Antes de construir um RAG**
>
> A Anthropic recomenda: se a base de conhecimento tiver menos de 200 mil tokens (cerca de 500 páginas), coloque-a inteira no prompt, com cache, e pule o RAG. As políticas do exemplo 03 cabem com folga.
{: .important }
