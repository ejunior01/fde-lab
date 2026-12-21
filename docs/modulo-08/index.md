---
title: "Módulo 08 · Construção de agentes"
description: Agent loop, provedores e streaming, MAF, Vercel AI SDK e Mastra, multiagente, workflows, intervenção humana, observabilidade, evals e deploy.
atualizado: 2026-12-20
---

Um agente é uma LLM chamada em loop, executando as ferramentas que ela pede. Este módulo vai do loop escrito à mão até uma equipe de agentes que sobrevive entre mensagens de WhatsApp.

## Objetivos de aprendizagem

- Implementar o agent loop e o tool calling sem framework, e entender cada mensagem que trafega.
- Usar o Microsoft Agent Framework para sessão, aprovação humana, middleware e workflows.
- Montar uma equipe de agentes com handoff e medir o roteamento com evals.
- Persistir conversas com checkpoints e se recuperar de falhas.
- Construir o mesmo agente em TypeScript com o Vercel AI SDK e o Mastra.
- Decidir entre workflow, agente único e multiagente, e onde uma pessoa aprova.
- Instrumentar agentes com OpenTelemetry e avaliá-los com pass@k e pass^k.
- Levar um agente para produção com CI, limites e implantação gradual.
- Construir um agente de voz com orçamento de latência e fallback para o teclado.
- Testar a segurança assumindo que o modelo foi comprometido.

## Unidades

<div class="cartoes">
  <a class="cartao" href="{{ '/modulo-08/agent-loop-provedores-e-streaming/' | relative_url }}"><strong>1. Agent loop, provedores e streaming</strong><span>Invariantes do loop, paradas, retentativas, IChatClient e eventos SSE.</span></a>
  <a class="cartao" href="{{ '/modulo-08/microsoft-agent-framework/' | relative_url }}"><strong>2. Microsoft Agent Framework passo a passo</strong><span>Agente, ferramentas, sessão, aprovação, workflows, handoff e checkpoints.</span></a>
  <a class="cartao" href="{{ '/modulo-08/vercel-ai-sdk-e-mastra/' | relative_url }}"><strong>3. Vercel AI SDK e Mastra</strong><span>O agente em TypeScript, com aprovação, workflows e testes sem chave.</span></a>
  <a class="cartao" href="{{ '/modulo-08/multiagente-workflows-e-intervencao-humana/' | relative_url }}"><strong>4. Multiagente, workflows e intervenção humana</strong><span>Padrões de composição, custo de multiagente, aprovações e pausas duráveis.</span></a>
  <a class="cartao" href="{{ '/modulo-08/observabilidade/' | relative_url }}"><strong>5. Observabilidade</strong><span>OpenTelemetry gen_ai, spans de agente, dados sensíveis e o que monitorar.</span></a>
  <a class="cartao" href="{{ '/modulo-08/evals-e-deploy/' | relative_url }}"><strong>6. Evals e deploy</strong><span>Graders, pass@k e pass^k, CI e a lista de produção.</span></a>
  <a class="cartao" href="{{ '/modulo-08/agentes-de-voz/' | relative_url }}"><strong>7. Agentes de voz</strong><span>Latência até o primeiro áudio, frases em streaming, interrupção, números e DTMF.</span></a>
  <a class="cartao" href="{{ '/modulo-08/seguranca-de-agentes/' | relative_url }}"><strong>8. Segurança: testando o raio de dano</strong><span>Ataques com um modelo comprometido simulado e o que o código contém.</span></a>
</div>

## Exemplos de código

| Pasta | O que mostra |
|---|---|
| [03-agente-dotnet](https://github.com/ejunior01/fde-lab/tree/main/03-agente-dotnet) | Agent loop, tool use, RAG com BM25 e 30 casos de eval, em HTTP puro |
| [04-agente-maf](https://github.com/ejunior01/fde-lab/tree/main/04-agente-maf) | O mesmo agente com o MAF |
| [05-workflow-maf](https://github.com/ejunior01/fde-lab/tree/main/05-workflow-maf) | Triagem e três especialistas com handoff |
| [06-whatsapp-checkpoints](https://github.com/ejunior01/fde-lab/tree/main/06-whatsapp-checkpoints) | A equipe como backend de WhatsApp, com checkpoints |
| [08-agente-ts](https://github.com/ejunior01/fde-lab/tree/main/08-agente-ts) | O agente em TypeScript, com Vercel AI SDK 7 e Mastra |
| [09-observabilidade](https://github.com/ejunior01/fde-lab/tree/main/09-observabilidade) | Traces OpenTelemetry de um agente MAF |
| [12-agente-voz](https://github.com/ejunior01/fde-lab/tree/main/12-agente-voz) | Agente de voz com Whisper e Piper locais |
| [13-seguranca](https://github.com/ejunior01/fde-lab/tree/main/13-seguranca) | Ataques contra o agente 03 com um modelo comprometido simulado |
