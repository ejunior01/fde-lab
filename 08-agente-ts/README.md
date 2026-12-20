# 08 · Agente em TypeScript (Vercel AI SDK 7 e Mastra)

O agente da Loja Aurora em TypeScript, duas vezes: com o **Vercel AI SDK 7** (`ToolLoopAgent`) e com o **Mastra**. Mesmas regras dos exemplos em .NET: autorização no código, aprovação humana para ação com efeito colateral, limite de passos.

## Rodar

Requer Node.js 22 ou mais recente.

```bash
npm install
npm run testar      # 20 verificações com um modelo falso: sem chave, sem rede
npm run tipos       # checagem de tipos
```

Com chave de API:

```bash
export ANTHROPIC_API_KEY="sua-chave"
npm run conversar   # conversa em streaming; pede confirmação antes de abrir chamado
```

O modelo padrão é `claude-haiku-5-5`. Para trocar, defina `CLAUDE_MODEL`.

## Arquivos

| Arquivo | Papel |
|---|---|
| `src/loja.ts` | Ferramentas e `ToolLoopAgent`, com `toolApproval` e `stopWhen` |
| `src/conversar.ts` | Conversa em streaming e o ciclo de aprovação |
| `src/testar.ts` | Testes do AI SDK com `MockLanguageModelV4` |
| `src/mastra.ts` | O mesmo agente no Mastra, com a política num hook `beforeToolCall` |
| `src/workflow-mastra.ts` | Workflow do Mastra: elegibilidade de troca em passos fixos |
| `src/testar-mastra.ts` | Testes do Mastra (agente e workflow) com o mesmo modelo falso |

## O que comparar com o exemplo 03

| Exemplo 03 (.NET, HTTP puro) | AI SDK |
|---|---|
| `for (volta < MaxVoltas)` | `stopWhen: isStepCount(8)` |
| JSON Schema escrito à mão | `inputSchema` com Zod, validado antes do `execute` |
| `confirmar` no `abrir_chamado` | `toolApproval: { abrirChamado: 'user-approval' }` |
| `ClaudeClient` | Provedor `@ai-sdk/anthropic`, trocável |
