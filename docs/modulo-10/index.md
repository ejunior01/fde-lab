---
title: "Módulo 10 · Second Brain"
description: Uma base de conhecimento persistente, pesquisável e compartilhada por pessoas e agentes, com captura, curadoria, busca, ciclo de vida e integração ao trabalho de desenvolvimento.
atualizado: 2026-12-20
---

Agentes começam toda sessão sem lembrar de nada, e pessoas esquecem o porquê das decisões em poucas semanas. Um **segundo cérebro** é o lugar onde esse conhecimento fica: decisões, procedimentos, conceitos e referências, escritos uma vez, achados quando necessário, revisados antes de envelhecer, e lidos tanto por pessoas quanto por agentes.

Para um FDE, é também o que se entrega ao cliente quando o projeto termina: o conhecimento que permite à equipe dele continuar sem você.

## Objetivos de aprendizagem

- Capturar e ingerir conhecimento com metadados que permitem achá-lo e confiar nele.
- Organizar notas por tipo, com curadoria e sem duplicatas.
- Combinar busca textual e semântica sobre a base.
- Compartilhar a base entre agentes via MCP sem abrir a porta ao envenenamento de memória.
- Manter o conteúdo vivo e ligado aos workflows de desenvolvimento.

## Unidades

<div class="cartoes">
  <a class="cartao" href="{{ '/modulo-10/captura-curadoria-e-busca/' | relative_url }}"><strong>1. Captura, curadoria e busca</strong><span>Notas atômicas, tipos, metadados, organização e busca textual e semântica.</span></a>
  <a class="cartao" href="{{ '/modulo-10/memoria-compartilhada-e-ciclo-de-vida/' | relative_url }}"><strong>2. Memória compartilhada e ciclo de vida</strong><span>Servidor MCP com curadoria, envenenamento de memória, revisão e integração com o desenvolvimento.</span></a>
</div>

## No laboratório

O [exemplo 10](https://github.com/ejunior01/fde-lab/tree/main/10-segundo-cerebro) é um segundo cérebro funcional: notas em Markdown, busca BM25, CLI de revisão e aprovação, e um servidor MCP compartilhado. `dotnet run -- testar` roda 17 checagens, inclusive dois agentes usando a mesma base.
