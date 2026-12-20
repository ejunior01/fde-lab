# 05 · Atendimento multiagente com handoff (MAF Workflows)

O atendimento do [exemplo 04](../04-agente-maf) dividido em uma equipe:

```
                 ┌──> trocas      trocas.md, garantia.md · consultar_pedido · abrir_chamado (com aprovação)
cliente ──> triagem ──> entregas    entrega.md · consultar_pedido
                 └──> financeiro  pagamento.md, conta.md
```

A triagem não responde dúvidas: só identifica o assunto e transfere. Cada especialista enxerga só os documentos e as ferramentas da sua área, e devolve o cliente para a triagem quando o assunto não é dele. A pergunta seguinte vai direto para quem atendeu por último.

Requer .NET 10 ou mais novo. Mantenha as pastas 03, 04 e 05 juntas, porque o 05 reaproveita a busca, os documentos, os evals e as ferramentas delas.

```bash
dotnet run -- grafo                         # mostra o grafo em Mermaid (sem chave de API)

export ANTHROPIC_API_KEY="sua-chave"        # PowerShell: $env:ANTHROPIC_API_KEY="sua-chave"
dotnet run                                  # conversa
dotnet run -- eval-rotas                    # cada pergunta chegou ao especialista certo?
dotnet run -- eval                          # os mesmos 30 casos do 03 e do 04
```

## Arquivos

| Arquivo | Papel |
|---|---|
| `Equipe.cs` | Cria os 4 agentes e monta o workflow de handoff. Comece por aqui. |
| `Atendimento.cs` | Roda um turno e traduz os eventos do workflow |
| `Program.cs` | Console, grafo e evals |
| `evals/rotas.json` | 14 casos de roteamento, 3 deles com pergunta de continuação |

## Como o handoff funciona

1. `CreateHandoffBuilderWith(triagem)` define quem atende primeiro.
2. `WithHandoffs(de, para)` cria uma ferramenta `handoff_to_<n>` em quem transfere. A descrição dela é a `Description` do agente de destino, e é por ela que o modelo escolhe. Descrição ruim significa roteamento ruim.
3. Quando um agente responde sem transferir, o turno acaba com um `WorkflowOutputEvent` que traz a conversa inteira.
4. Ferramenta com `ApprovalRequiredAIFunction` pausa o workflow com um `RequestInfoEvent`. Você responde com `SendResponseAsync`.

## Duas pegadinhas encontradas aqui

- **Sem eventos de resposta.** Para receber o texto em streaming, o builder precisa de `.EmitAgentResponseUpdateEvents(true)`.
- **`EnableReturnToPrevious` exige a mesma execução.** O exemplo oficial cria uma execução por turno. Assim, quem atendeu por último se perde e toda pergunta volta à triagem. Aqui, `Atendimento` mantém uma execução aberta por conversa e só a recria depois de uma falha, reenviando o histórico.

## Em um cliente real

- **Avalie o roteamento separado da resposta.** Em multiagente, mandar para o lugar errado é a falha mais comum, e o `eval` sozinho não mostra isso.
- **Escopo menor dá mais segurança.** O financeiro não tem `consultar_pedido`, então não consegue ver pedidos, por mais que alguém tente.
- **Num bot de WhatsApp**, a execução não fica aberta por dias. Use os checkpoints do MAF (`CheckpointManager`) para salvar e retomar a conversa.
- **`IncludeDetailedErrors`** manda a mensagem da exceção para o modelo. Isso ajuda o modelo a se corrigir, mas não deixe dado sensível nas mensagens de erro.
