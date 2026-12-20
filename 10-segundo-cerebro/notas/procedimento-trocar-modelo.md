---
titulo: Trocar a versão do modelo em produção
tipo: procedimento
tags: [deploy, evals, modelos]
fonte: modulo-08 do fde-lab
autor: edvan
status: aprovada
atualizado: 2026-12-20
revisar_em: 2027-02-01
---
1. Fixe a versão nova em `CLAUDE_MODEL` num ambiente de teste.
2. Rode `dotnet run -- eval` no exemplo 03 e compare a taxa de acerto, o custo e a latência com a versão atual.
3. Se os evals de regressão continuarem perto de 100%, libere para uma parte do tráfego.
4. Acompanhe os painéis de custo e de transferências para humano por uma semana antes de liberar para todos.
