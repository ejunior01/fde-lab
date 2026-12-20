---
title: "Módulo 06 · MCP"
description: Model Context Protocol, da arquitetura à segurança, com um servidor real em C#.
atualizado: 2026-12-20
---

O Model Context Protocol (MCP) é um padrão aberto para ligar aplicações de IA a ferramentas e dados. Em vez de cada aplicação escrever uma integração para cada sistema, o sistema expõe um **servidor MCP** uma vez, e qualquer aplicação compatível o usa.

Para um FDE, MCP é uma forma padronizada de entregar os sistemas do cliente (ERP, CRM, banco) para qualquer agente, inclusive os que o cliente já usa.

## Objetivos de aprendizagem

- Explicar a arquitetura do MCP: host, cliente, servidor, camada de dados e transportes.
- Entender o que mudou na especificação 2026-07-28, que tornou o protocolo sem estado.
- Diferenciar ferramentas, recursos e prompts, e saber quem controla cada um.
- Construir, testar e publicar um servidor MCP em C#.
- Reconhecer as ameaças típicas (envenenamento de ferramentas, injeção de prompt, *confused deputy*) e aplicar as defesas.

## Unidades

<div class="cartoes">
  <a class="cartao" href="{{ '/modulo-06/fundamentos-do-mcp/' | relative_url }}"><strong>1. Fundamentos do MCP</strong><span>Arquitetura, transportes, primitivas e o protocolo sem estado de 2026.</span></a>
  <a class="cartao" href="{{ '/modulo-06/servidor-mcp-em-csharp/' | relative_url }}"><strong>2. Construindo um servidor em C#</strong><span>O exemplo 07 linha a linha, testes, integração com hosts e com o MAF.</span></a>
  <a class="cartao" href="{{ '/modulo-06/seguranca-no-mcp/' | relative_url }}"><strong>3. Permissões, autenticação e segurança</strong><span>OAuth, a tríade letal, OWASP MCP Top 10 e um checklist.</span></a>
</div>

## Exemplo de código

[07-mcp-servidor](https://github.com/ejunior01/fde-lab/tree/main/07-mcp-servidor): as ferramentas, as políticas e um prompt da loja como servidor MCP, com um cliente de teste e um agente MAF.
