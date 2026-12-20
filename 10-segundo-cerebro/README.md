# 10 · Segundo cérebro

Uma base de conhecimento persistente, pesquisável e compartilhada por pessoas e agentes. As notas são arquivos Markdown em `notas/`, com metadados no front matter; um servidor MCP deixa qualquer agente buscar e propor notas.

## Rodar

```bash
dotnet run -- testar                       # 17 checagens, inclusive dois agentes via MCP; deve terminar com "Tudo certo."
dotnet run -- buscar "quanto custa ler do cache"
dotnet run -- revisar                      # notas com a data de revisão vencida
dotnet run -- rascunhos                    # notas propostas por agentes, à espera de aprovação
dotnet run -- aprovar <id>                 # curadoria: uma pessoa aprova
```

Como servidor MCP (por exemplo no Claude Code):

```bash
claude mcp add segundo-cerebro --env CEREBRO_PASTA="$PWD/notas" --env CEREBRO_AUTOR=claude-code \
  -- dotnet run --project "$PWD"
```

## Uma nota

```markdown
---
titulo: Usar cache de prompt no atendimento
tipo: decisao                  # decisao | procedimento | conceito | referencia
tags: [custos, claude-api, atendimento]
fonte: modulo-01 do fde-lab    # obrigatória: de onde veio
autor: edvan                   # quem escreveu; via MCP, vem de CEREBRO_AUTOR
status: aprovada               # notas de agentes entram como rascunho
atualizado: 2026-12-01
revisar_em: 2027-06-01         # quando a nota pode estar desatualizada
---
```

## Regras

- **Rascunho até uma pessoa aprovar.** Notas criadas por ferramenta não aparecem nas buscas antes da aprovação: um agente enganado não consegue envenenar a memória dos outros.
- **Fonte obrigatória, sem duplicatas** (por nome de arquivo ou por título).
- **Notas guardam fatos, não ordens.** Textos com cara de instrução para agentes e caracteres invisíveis são recusados.
- **Identidade pela configuração.** O autor vem de `CEREBRO_AUTOR`, não de um argumento que o modelo preenche.
- **Recarga automática.** Cada servidor percebe quando outro processo muda a pasta.
