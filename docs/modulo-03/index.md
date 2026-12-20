---
title: "Módulo 03 · Context Engineering"
description: Como escolher, guardar, resumir e dividir o contexto de agentes, com controle de custo.
atualizado: 2026-12-20
---

O [módulo 01]({{ '/modulo-01/' | relative_url }}) mostrou que o contexto é limitado, caro e piora quando cresce demais. Este módulo trata do que fazer com isso: decidir o que entra, lembrar do que saiu, resumir o que ficou velho e dividir o trabalho entre agentes sem estourar o orçamento.

## Objetivos de aprendizagem

Ao final deste módulo, você será capaz de:

- Diferenciar prompt engineering de context engineering e desenhar cada parte do contexto de um agente.
- Escolher entre recuperar contexto antes da chamada e deixar o agente buscar quando precisar.
- Projetar memória de curto, médio e longo prazo para um agente de atendimento.
- Aplicar compactação, limpeza de resultados de ferramentas e notas persistentes, sabendo o custo de cada uma.
- Montar um orçamento de tokens por componente e controlar o custo em produção.
- Passar contexto entre agentes e entre sessões sem perder o que importa.

## Pré-requisitos

- [Janela de contexto, preço e cache]({{ '/modulo-01/janela-de-contexto-preco-e-cache/' | relative_url }}), do módulo 01.
- Ter lido o código do [exemplo 03](https://github.com/ejunior01/fde-lab/tree/main/03-agente-dotnet) ajuda, porque as unidades o usam como caso de estudo.

## Unidades

<div class="cartoes">
  <a class="cartao" href="{{ '/modulo-03/anatomia-e-selecao-de-contexto/' | relative_url }}"><strong>1. Anatomia e seleção do contexto</strong><span>Limites reais, prompt de sistema, ferramentas, exemplos e recuperação just-in-time.</span></a>
  <a class="cartao" href="{{ '/modulo-03/memoria-e-compactacao/' | relative_url }}"><strong>2. Memória, compactação e sumarização</strong><span>Memória em camadas, MemGPT, memory tool, compactação e limpeza de contexto.</span></a>
  <a class="cartao" href="{{ '/modulo-03/orcamento-de-tokens-e-handoffs/' | relative_url }}"><strong>3. Orçamento de tokens e handoffs</strong><span>Medir, orçar e cortar custo, subagentes e passagem de contexto entre agentes e sessões.</span></a>
</div>

> **Mapa da ementa**
>
> As seis partes da ementa estão distribuídas assim: *context window e limites* e *seleção e recuperação* na unidade 1; *memória de curto, médio e longo prazo* e *compactação e sumarização* na unidade 2; *token budget* e *handoffs entre agentes e sessões* na unidade 3.
{: .note }
