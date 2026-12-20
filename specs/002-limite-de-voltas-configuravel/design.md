# Design: limite de voltas configurável

## Mudanças

### `Agente.cs`

- A constante `MaxVoltas` vira o parâmetro `int maxVoltas = 8` do construtor (R1, R3). O valor padrão mantém o comportamento atual para quem não configura nada.
- Ao sair do loop sem resposta final, registra no log `[limite] N voltas; ferramentas: ...` antes da mensagem de transferência (R5, R6).
- A checagem do orçamento (spec 001) continua no início de cada volta. Como ela vem antes da chamada, o orçamento encerra primeiro quando os dois valem ao mesmo tempo (R7).

### `Configuracao.cs` (novo)

- `LerMaxVoltas(string? valor, Action<string>? aviso)`: ausente ou vazio dá 8 sem aviso; inválido ou fora de 1 a 20 dá 8 com aviso (R3, R4).
- `LerOrcamento` sai de `TestesOrcamento` e vem para cá: leitura de configuração não é código de teste.

### `ApiFalsa.cs` (novo)

- A API falsa e os construtores de respostas (`Texto`, `PedeFerramenta`) saem de `TestesOrcamento` para serem usados pelos testes das duas specs.

### `Program.cs`

- Lê `LOJA_MAX_VOLTAS` com `LerMaxVoltas`, avisando no stderr.
- Novo comando `testar-voltas`.

## Decisões

| Decisão | Alternativa descartada | Por quê |
|---|---|---|
| Faixa de 1 a 20 | Sem limite superior | Um valor alto demais anula a trava contra loop e conta infinita |
| Valor inválido usa o padrão e avisa | Recusar iniciar | O atendimento não deve cair por um erro de configuração; o aviso no stderr aparece nos logs |
| Parâmetro do construtor | Ler a variável dentro do `Agente` | O `Agente` continua testável sem variáveis de ambiente |

## Riscos

- Um limite baixo demais (1 ou 2) impede o agente de consultar uma ferramenta e responder. Documentar no README que o mínimo útil com ferramentas é 2.
