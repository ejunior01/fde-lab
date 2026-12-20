---
title: "Módulo 04 · Rules"
description: Arquivos de instrução para agentes de código (AGENTS.md, CLAUDE.md, regras do Cursor e do Copilot), como escrevê-los e como mantê-los.
atualizado: 2026-12-20
---

Agentes de código começam cada sessão sem saber nada do projeto. **Rules** (regras, ou arquivos de instrução) são o contexto que você escreve uma vez e o agente carrega sempre: comandos, arquitetura, convenções e o que verificar antes de concluir.

É context engineering aplicado ao repositório: o que entra sempre ocupa a janela em toda sessão, então cada linha precisa valer o espaço.

## Objetivos de aprendizagem

- Conhecer os formatos (AGENTS.md, CLAUDE.md, regras do Cursor e do Copilot) e quem lê cada um.
- Entender escopo, hierarquia e precedência das instruções.
- Escrever regras de arquitetura, código, qualidade e verificação que o agente consegue seguir.
- Evitar sobrecarga de contexto e manter as regras vivas.

## Unidades

<div class="cartoes">
  <a class="cartao" href="{{ '/modulo-04/arquivos-de-instrucao/' | relative_url }}"><strong>1. Arquivos de instrução e hierarquia</strong><span>Formatos, escopos, precedência, importações e regras por caminho.</span></a>
  <a class="cartao" href="{{ '/modulo-04/escrevendo-e-mantendo-regras/' | relative_url }}"><strong>2. Escrevendo e mantendo regras</strong><span>O que colocar, o que deixar de fora, verificação e evolução.</span></a>
</div>

## No laboratório

O próprio repositório tem um [`AGENTS.md`](https://github.com/ejunior01/fde-lab/blob/main/AGENTS.md) e um [`CLAUDE.md`](https://github.com/ejunior01/fde-lab/blob/main/CLAUDE.md) reais, usados como exemplo nas duas unidades.
