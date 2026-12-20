---
title: "Módulo 11 · OpenClaw"
description: Um agente pessoal autônomo, multicanal e disponível o tempo todo, com gateway, workspace, canais, sessões, memória, skills, automações, segurança e deploy.
atualizado: 2026-12-20
---

O OpenClaw é um agente pessoal que roda na sua máquina ou num servidor e conversa com você pelos aplicativos que você já usa (WhatsApp, Telegram, Slack, Discord e outros). Ele lê e escreve arquivos, executa comandos, navega, lembra entre sessões e acorda sozinho em horários marcados.

Ele é também o melhor estudo de caso do que acontece quando um agente com muito poder fica exposto: o crescimento explosivo em 2026 veio junto com dezenas de milhares de instâncias abertas na internet e centenas de skills maliciosas. As duas unidades tratam das duas metades.

> **Sobre o laboratório**
>
> O OpenClaw não foi instalado neste laboratório: ele precisa de contas reais de mensageria e de acesso amplo à máquina. As unidades se apoiam na documentação oficial e em relatórios de segurança, e ligam cada conceito ao que já foi construído nos exemplos (o backend de WhatsApp do 06, o segundo cérebro do 10, as skills do módulo 05).
{: .note }

## Objetivos de aprendizagem

- Descrever a arquitetura de gateway, runtime e workspace.
- Configurar canais, políticas de mensagem direta e escopo de sessões.
- Entender memória, ferramentas e skills num agente pessoal.
- Escolher entre heartbeat e cron para automações.
- Avaliar e reduzir os riscos de um agente disponível 24/7.

## Unidades

<div class="cartoes">
  <a class="cartao" href="{{ '/modulo-11/arquitetura-canais-e-sessoes/' | relative_url }}"><strong>1. Arquitetura, canais e sessões</strong><span>Gateway, runtime, workspace, canais, sessões, memória, ferramentas e skills.</span></a>
  <a class="cartao" href="{{ '/modulo-11/automacoes-seguranca-e-deploy/' | relative_url }}"><strong>2. Automações, segurança e deploy</strong><span>Heartbeat e cron, agente 24/7, incidentes de 2026, permissões e implantação segura.</span></a>
</div>
