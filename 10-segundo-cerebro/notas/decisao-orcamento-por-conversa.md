---
titulo: Orçamento de tokens por conversa
tipo: decisao
tags: [custos, agentes, spec]
fonte: specs/001-orcamento-de-tokens
autor: edvan
status: aprovada
atualizado: 2026-12-20
revisar_em: 2027-03-20
---
## Decisão
Limitar cada conversa por `LOJA_ORCAMENTO_TOKENS`. Ao atingir o limite, transferir para um atendente humano em vez de derrubar a conversa.

## Risco aceito
A checagem acontece antes de cada chamada, então o total pode passar do teto em até uma chamada.
