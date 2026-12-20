---
titulo: Usar cache de prompt no atendimento
tipo: decisao
tags: [custos, claude-api, atendimento]
fonte: modulo-01 do fde-lab
autor: edvan
status: aprovada
atualizado: 2026-12-01
revisar_em: 2027-06-01
---
## Contexto
O prompt de sistema e as definições de ferramentas do atendente se repetem em toda chamada.

## Decisão
Marcar o fim das ferramentas e do sistema com `cache_control` (TTL de 5 minutos). Leituras de cache custam 10% do preço de entrada.

## Consequências
A primeira chamada de cada janela custa 25% a mais (gravação). Vale quando há mais de uma chamada em 5 minutos, o que acontece em quase toda conversa com ferramentas.
