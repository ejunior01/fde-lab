---
title: "Módulo 12 · Hermes"
description: O Hermes Agent, da Nous Research, um agente autônomo que cria e melhora as próprias skills e acumula memória com o uso, com gateways, automações, subagentes, MCP, contêineres e segurança.
atualizado: 2026-12-20
---

O **Hermes Agent** é um agente de código aberto (MIT) da Nous Research, o laboratório dos modelos Hermes. Ele se apresenta como um agente que fica mais capaz quanto mais tempo roda: ao resolver um problema difícil, escreve uma skill para não esquecer como; ao longo das sessões, mantém notas sobre o ambiente e sobre você.

Se o OpenClaw (módulo 11) é o caso de estudo de um agente pessoal multicanal, o Hermes é o caso de estudo do **ciclo de aprendizado**: o que acontece quando o próprio agente escreve as instruções que vai seguir depois.

> **Sobre o laboratório**
>
> O Hermes não foi instalado neste laboratório: o instalador oficial é um script remoto, e o agente precisa de contas de provedores e de mensageria. As unidades se apoiam na documentação oficial e ligam cada conceito aos exemplos já construídos.
{: .note }

## Objetivos de aprendizagem

- Configurar modelos e provedores, com fallback.
- Explicar o ciclo de aprendizado: criação, melhoria e curadoria de skills pelo agente.
- Descrever a memória persistente em camadas e seus limites.
- Usar gateways de mensagens e de ferramentas, automações agendadas e subagentes.
- Conectar MCP e conter o agente com contêineres e aprovações.

## Unidades

<div class="cartoes">
  <a class="cartao" href="{{ '/modulo-12/modelos-learning-loop-e-memoria/' | relative_url }}"><strong>1. Modelos, learning loop e memória</strong><span>Provedores, skills criadas pelo agente, curador e memória em camadas.</span></a>
  <a class="cartao" href="{{ '/modulo-12/gateways-automacoes-e-seguranca/' | relative_url }}"><strong>2. Gateways, automações e segurança</strong><span>Mensageria, Tool Gateway, cron, subagentes, MCP, backends de execução e aprovações.</span></a>
</div>
