# Tarefas: orçamento de tokens por conversa

Cada tarefa cita os requisitos que atende. Marque `[x]` ao concluir.

- [x] **T1.** `ClaudeClient`: criar `record Uso` com os quatro campos, `Total` e `+`. (R1)
- [x] **T2.** `ClaudeClient`: `EnviarAsync` devolve `(JsonObject Json, Uso Uso)` lido de `usage`; `TokensEntrada` soma os três campos de entrada. (R1, R2)
- [x] **T3.** `ClaudeClient`: aceitar um `HttpMessageHandler` opcional no construtor. (testes)
- [x] **T4.** `Agente`: aceitar `long? orcamento`, expor `UsoDaConversa` e `UsoPorChamada`, somar o uso de cada chamada. (R1, R2, R4)
- [x] **T5.** `Agente`: antes de cada chamada, se o orçamento foi atingido, encerrar o turno com a mensagem de transferência. (R3, R5)
- [x] **T6.** `Program.cs`: ler `LOJA_ORCAMENTO_TOKENS` com validação; valor inválido = sem orçamento. (R6)
- [x] **T7.** `TestesOrcamento.cs` e comando `testar-orcamento`, cobrindo CA1 a CA5 com uma API falsa. (todos)
- [x] **T8.** README do exemplo 03: documentar a variável e o excedente máximo de uma chamada.
- [x] **T9.** Verificação: `dotnet build` sem avisos em 03, `testar-orcamento` e `eval-busca` passando, 04 a 07 compilando.
