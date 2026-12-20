---
titulo: pass@k e pass^k
tipo: conceito
tags: [evals, metricas]
fonte: Anthropic, Demystifying evals for AI agents (2026)
autor: edvan
status: aprovada
atualizado: 2026-12-20
---
pass@k é a chance de pelo menos uma de k tentativas acertar: 1 - (1 - p)^k. Mede se o agente consegue.

pass^k é a chance de todas as k tentativas acertarem: p^k. Mede se o agente acerta sempre, e é a métrica de produtos que falam com clientes. Com p = 0,8, pass^3 = 0,512.
