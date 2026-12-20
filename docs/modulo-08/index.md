---
title: "Módulo 08 · Construção de agentes"
description: Agent loop, tool calling, multiagente, workflows, intervenção humana e evals.
atualizado: 2026-12-20
---

Um agente é uma LLM chamada em loop, executando as ferramentas que ela pede. Este módulo vai do loop escrito à mão até uma equipe de agentes que sobrevive entre mensagens de WhatsApp.

## Objetivos de aprendizagem

- Implementar o agent loop e o tool calling sem framework, e entender cada mensagem que trafega.
- Usar o Microsoft Agent Framework para sessão, aprovação humana, middleware e workflows.
- Montar uma equipe de agentes com handoff e medir o roteamento com evals.
- Persistir conversas com checkpoints e se recuperar de falhas.

## Unidades

<div class="cartoes">
  <a class="cartao" href="{{ '/modulo-08/microsoft-agent-framework/' | relative_url }}"><strong>1. Microsoft Agent Framework passo a passo</strong><span>Agente, ferramentas, sessão, aprovação, workflows, handoff e checkpoints.</span></a>
</div>

> **Em breve**
>
> Observabilidade com OpenTelemetry, deploy e o Vercel AI SDK e o Mastra, que a ementa cobre em TypeScript.
{: .note }

## Exemplos de código

| Pasta | O que mostra |
|---|---|
| [03-agente-dotnet](https://github.com/ejunior01/fde-lab/tree/main/03-agente-dotnet) | Agent loop, tool use, RAG com BM25 e 30 casos de eval, em HTTP puro |
| [04-agente-maf](https://github.com/ejunior01/fde-lab/tree/main/04-agente-maf) | O mesmo agente com o MAF |
| [05-workflow-maf](https://github.com/ejunior01/fde-lab/tree/main/05-workflow-maf) | Triagem e três especialistas com handoff |
| [06-whatsapp-checkpoints](https://github.com/ejunior01/fde-lab/tree/main/06-whatsapp-checkpoints) | A equipe como backend de WhatsApp, com checkpoints |
