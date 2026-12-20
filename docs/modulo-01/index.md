---
title: "Módulo 01 · LLMs"
description: Como um modelo de linguagem funciona, quanto custa usá-lo e quais tipos existem.
atualizado: 2026-12-20
---

Este módulo cobre o que acontece dentro de uma LLM e as consequências práticas disso para quem constrói sistemas: o que cabe no contexto, quanto custa cada chamada e qual modelo escolher.

## Objetivos de aprendizagem

Ao final deste módulo, você será capaz de:

- Explicar, passo a passo, como uma LLM transforma texto em uma previsão do próximo token.
- Calcular o custo de uma conversa com agente, com e sem cache de prompt.
- Explicar por que mais contexto pode piorar a resposta.
- Distinguir modelo base, instruct e de raciocínio, e modelo denso de MoE.
- Estimar a memória necessária para rodar um modelo localmente.

## Pré-requisitos

- Experiência com C# ou outra linguagem.
- Noção de matriz e de multiplicação de matrizes ajuda, mas não é obrigatória.

## Unidades

<div class="cartoes">
  <a class="cartao" href="{{ '/modulo-01/como-funciona-uma-llm/' | relative_url }}"><strong>1. Como funciona uma LLM</strong><span>Fundamentos de IA, tokens, embeddings, attention, treino e geração.</span></a>
  <a class="cartao" href="{{ '/modulo-01/janela-de-contexto-preco-e-cache/' | relative_url }}"><strong>2. Janela de contexto, preço e cache</strong><span>Limites, context rot, custo por token e prompt caching.</span></a>
  <a class="cartao" href="{{ '/modulo-01/tipos-de-llms-e-modelos-locais/' | relative_url }}"><strong>3. Tipos de LLMs, principais modelos e modelos locais</strong><span>Do modelo base ao assistente, MoE, pesos abertos, quantização e Ollama.</span></a>
</div>

## Exemplos de código usados

- [01-mini-llm-csharp](https://github.com/ejunior01/fde-lab/tree/main/01-mini-llm-csharp): Transformer do zero em C#.
- [02-mini-llm-python](https://github.com/ejunior01/fde-lab/tree/main/02-mini-llm-python): o mesmo modelo em Python puro.
