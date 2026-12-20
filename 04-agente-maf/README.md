# 04 · O mesmo agente com Microsoft Agent Framework

Refaz o [exemplo 03](../03-agente-dotnet) com o MAF. Usa os mesmos documentos e os mesmos 30 casos de eval, lidos da pasta do 03. Por isso, mantenha as duas pastas juntas.

Requer .NET 10 ou mais novo e uma chave de API.

```bash
export ANTHROPIC_API_KEY="sua-chave"        # PowerShell: $env:ANTHROPIC_API_KEY="sua-chave"
dotnet run                                  # conversa
dotnet run -- eval                          # roda os 30 casos (consome tokens)
```

O modelo padrão é `claude-haiku-5-5`. Para trocar, defina `CLAUDE_MODEL`.

## O que mudou do 03 para o 04

| Assunto | 03, à mão | 04, MAF |
|---|---|---|
| Loop de ferramentas | `for` em `Agente.cs` | `FunctionInvokingChatClient`, já embutido |
| Schema da ferramenta | JSON escrito à mão | Gerado da assinatura e de `[Description]` |
| Histórico | `JsonArray` | `AgentSession` |
| RAG | Uma ferramenta comum | `TextSearchProvider` |
| Confirmação | Callback no meio da ferramenta | `ApprovalRequiredAIFunction`: o agente pausa e devolve o pedido |
| Log | Chamada dentro do loop | Middleware com `.Use(...)` |
| HTTP e retry | `ClaudeClient.cs` | SDK da Anthropic |

## O que o framework não resolve

- **Autorização:** quem pode ver qual pedido continua no seu código.
- **Qualidade:** instruções, descrições das ferramentas e evals continuam sendo trabalho seu.
- **Padrões que convém revisar:** o limite padrão é de 40 voltas (aqui, 8), e erro de argumento chega ao modelo só como "Function failed" (aqui, o middleware manda o motivo).

## Quando usar cada um

Use o 03 para entender o que acontece ou quando quiser zero dependências. Use o MAF quando precisar de sessão, aprovação, telemetria, troca de modelo ou vários agentes.
