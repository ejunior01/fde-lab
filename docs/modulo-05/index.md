---
title: "Módulo 05 · Skills"
description: Agent Skills, o formato aberto para empacotar conhecimento procedural em pastas que o agente carrega sob demanda.
atualizado: 2026-12-20
---

Regras (módulo 04) entram em toda sessão. **Skills** são o oposto: pastas com instruções, scripts e materiais que o agente só carrega quando a tarefa pede. É a forma de dar a um agente generalista o conhecimento de um especialista, sem pagar por esse conhecimento em toda chamada.

## Objetivos de aprendizagem

- Descrever a anatomia de uma skill e os três níveis de *progressive disclosure*.
- Organizar scripts, referências e assets.
- Escrever descrições que ativam a skill no momento certo.
- Compor skills com MCP e com outras skills.
- Testar, versionar e distribuir skills com segurança.

## Unidades

<div class="cartoes">
  <a class="cartao" href="{{ '/modulo-05/anatomia-de-uma-skill/' | relative_url }}"><strong>1. Anatomia e progressive disclosure</strong><span>SKILL.md, campos, níveis de carregamento, scripts, referências, gatilhos e composição.</span></a>
  <a class="cartao" href="{{ '/modulo-05/criando-testando-e-distribuindo-skills/' | relative_url }}"><strong>2. Criando, testando e distribuindo</strong><span>A skill nova-aula passo a passo, testes de ativação, versões e distribuição.</span></a>
</div>

## No laboratório

A skill [`nova-aula`](https://github.com/ejunior01/fde-lab/tree/main/.claude/skills/nova-aula) do fde-lab ensina um agente a criar aulas neste site, com o formato, as regras de conteúdo e um script que verifica o resultado.
