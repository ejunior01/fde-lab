# 07 · Servidor MCP da loja

As ferramentas, as políticas e um prompt da Loja Aurora expostos como **servidor MCP**, com o SDK oficial em C# (`ModelContextProtocol` 2.5.0, protocolo 2026-07-28). Qualquer host compatível (Claude, VS Code, um agente seu) pode usá-los.

Requer .NET 10. Mantenha a pasta `03-agente-dotnet` ao lado, porque as políticas e a busca vêm dela.

```bash
dotnet run -- testar     # sobe o servidor e o testa como cliente MCP (sem chave de API)
dotnet run -- agente     # um agente MAF usando as ferramentas do servidor (precisa de ANTHROPIC_API_KEY)
dotnet run               # o servidor puro, via stdio (é assim que um host o inicia)
```

## O que o servidor oferece

| Primitiva | Nome | Quem decide usar |
|---|---|---|
| Ferramenta | `pedidos_consultar` (só leitura) | O modelo |
| Ferramenta | `politicas_buscar` (só leitura) | O modelo |
| Ferramenta | `chamados_abrir` (altera estado) | O modelo, com confirmação do host |
| Recurso | `politicas://{arquivo}` | A aplicação |
| Prompt | `responder_reclamacao` | O usuário |

## Usar no Claude Code ou no Claude Desktop

Publique o servidor (`dotnet publish -c Release`) e registre o executável na configuração de MCP do host, por exemplo:

```json
{
  "mcpServers": {
    "loja-aurora": {
      "command": "/caminho/para/McpLoja",
      "env": { "LOJA_CLIENTE_ID": "C-01" }
    }
  }
}
```

## Decisões que importam

- **Logs no stderr.** Em stdio, o stdout é o canal do protocolo.
- **Identidade pela configuração.** O cliente atendido vem de `LOJA_CLIENTE_ID`, nunca de um argumento que o modelo possa inventar.
- **`McpException` para erros que o modelo deve ler.** Outras exceções viram uma mensagem genérica.
- **Recurso com nome validado.** `politicas://..%2F..%2Fsegredo.md` é recusado.

A explicação completa está no [módulo 06 do site](https://ejunior01.github.io/fde-lab/modulo-06/).

## Skill `atendimento-de-troca`

O servidor dá o **acesso** (consultar pedido, buscar política, abrir chamado); a skill em [`skills/atendimento-de-troca`](skills/atendimento-de-troca/SKILL.md) dá o **procedimento**: em que ordem chamar, que consulta usar para cada motivo, e só abrir chamado com confirmação. Os prazos não estão na skill: ela manda buscá-los na política, que é a única fonte.

Para usar no Claude Code com este servidor, copie a pasta para `.claude/skills/` do projeto (ou `~/.claude/skills/`).

O `testar` confere que a skill só cita ferramentas que existem e que cada consulta sugerida acha a política certa. Essa checagem achou um defeito na primeira versão: a consulta de garantia misturava prazo e procedimento, e a busca devolvia só o procedimento.

Para testar a ativação, use os pedidos de [`skills/ativacao-atendimento-de-troca.json`](skills/ativacao-atendimento-de-troca.json): cinco que devem ativar a skill e cinco que não devem.
