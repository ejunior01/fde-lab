---
title: "Módulo 07 · Spec-Driven Development"
description: Escrever a especificação antes do código e usá-la como fonte de verdade para o agente, com requisitos em EARS, design, tarefas e verificação.
atualizado: 2026-12-20
---

Com um agente de código, o gargalo deixa de ser escrever código e passa a ser **dizer exatamente o que construir** e **verificar que foi construído**. Spec-driven development (SDD) ataca os dois: a especificação vem antes do código, vira a fonte de verdade para pessoas e agente, e define o que significa "pronto".

Para um FDE, isso é o dia a dia: transformar o pedido vago de um cliente em requisitos verificáveis, combinar o desenho antes de construir e provar que a entrega atende.

## Objetivos de aprendizagem

- Explicar o que é SDD, seus níveis e quando vale o custo.
- Escrever requisitos verificáveis com a notação EARS.
- Encadear requisitos → design → tarefas → implementação → verificação.
- Conhecer GitHub Spec Kit, Kiro e o fluxo do Claude Code.
- Aplicar o processo de ponta a ponta numa funcionalidade real.

## Unidades

<div class="cartoes">
  <a class="cartao" href="{{ '/modulo-07/fundamentos-de-sdd/' | relative_url }}"><strong>1. Fundamentos: specs, EARS e ferramentas</strong><span>O que é uma spec, os três artefatos, EARS, Spec Kit, Kiro e Claude Code.</span></a>
  <a class="cartao" href="{{ '/modulo-07/sdd-na-pratica/' | relative_url }}"><strong>2. SDD na prática</strong><span>Orçamento de tokens no agente 03, do requisito ao teste que prova a entrega.</span></a>
</div>

## No laboratório

A pasta [`specs/001-orcamento-de-tokens`](https://github.com/ejunior01/fde-lab/tree/main/specs/001-orcamento-de-tokens) tem os três artefatos de uma funcionalidade real do exemplo 03, e `dotnet run -- testar-orcamento` verifica cada critério de aceite sem chave de API.
