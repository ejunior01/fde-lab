# Design: orçamento de tokens por conversa

## Visão geral

O controle fica no `Agente`, que já é o dono do loop e do histórico. O `ClaudeClient` passa a devolver o uso de cada chamada, em vez de só acumular.

```
Agente.ResponderAsync
  └─ para cada volta do loop:
       ├─ orçamento atingido?  ── sim ──> resposta de transferência (R3, R5)
       └─ não ──> ClaudeClient.EnviarAsync ──> Uso da chamada ──> soma (R1, R2)
```

## Mudanças

### `ClaudeClient.cs`

- Novo `record Uso(long Entrada, long GravacaoCache, long LeituraCache, long Saida)` com `Total` e operador `+`.
- `EnviarAsync` devolve a resposta e o `Uso` da chamada, lido de `usage` (`input_tokens`, `cache_creation_input_tokens`, `cache_read_input_tokens`, `output_tokens`).
- Construtor aceita um `HttpMessageHandler` opcional. É o ponto de teste: os testes usam um handler falso, sem rede e sem chave.
- `TokensEntrada` passa a somar os três campos de entrada (corrige a subestimação com cache).

### `Agente.cs`

- Construtor aceita `long? orcamento` (R4: `null` = sem limite).
- Propriedade `Uso UsoDaConversa` (R1) e lista `UsoPorChamada` (R2).
- Antes de **cada** chamada à API, dentro do loop: se `orcamento` existe e `UsoDaConversa.Total >= orcamento`, encerra o turno com a mensagem de transferência (R3 e R5).
- O histórico continua válido: a mensagem de transferência entra como turno do assistente, depois da última mensagem do usuário (que pode ser um `tool_result`).

### `Program.cs`

- Lê `LOJA_ORCAMENTO_TOKENS`. Valor ausente, vazio, não numérico ou menor ou igual a zero = sem orçamento (R6, CA5).
- Novo comando `dotnet run -- testar-orcamento`, que roda os critérios de aceite com o handler falso.

## Decisões

| Decisão | Alternativa descartada | Por quê |
|---|---|---|
| Checar antes da chamada | Checar depois e descartar a resposta | Não gastar tokens com uma resposta que será descartada |
| Orçamento em tokens totais | Em reais | Independe do modelo, do câmbio e de mudanças de preço |
| Handler falso nos testes | Servidor HTTP simulado | Mais simples, sem porta, sem processo, roda em qualquer CI |
| A checagem pode estourar o limite em uma chamada | Estimar a próxima chamada antes | A estimativa exigiria contar tokens antes de cada chamada. O excedente máximo é uma chamada, aceitável para o objetivo |

## Riscos

- O total pode passar do orçamento em até uma chamada (ver decisões). Documentar no README.
