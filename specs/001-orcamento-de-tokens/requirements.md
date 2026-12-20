# Requisitos: orçamento de tokens por conversa

## Contexto

O agente do exemplo 03 não tem limite de gasto por conversa. Um cliente que conversa por muito tempo, ou um loop de ferramentas que não converge, pode gerar custo ilimitado, porque o custo de entrada cresce com o quadrado do número de voltas (módulo 01). O `ClaudeClient` também soma só `input_tokens` e subestima o total quando há cache (módulo 03).

## História

Como **operador do atendimento**, quero **um teto de tokens por conversa**, para que **nenhuma conversa custe mais do que o previsto** e o cliente seja passado a um humano quando o teto for atingido.

## Requisitos (EARS)

| ID | Tipo | Requisito |
|---|---|---|
| R1 | Ubíquo | O agente deve somar, por conversa, os tokens de entrada sem cache, de gravação de cache, de leitura de cache e de saída de todas as chamadas à API. |
| R2 | Evento | Quando uma chamada à API terminar, o agente deve registrar os quatro valores de uso dessa chamada. |
| R3 | Comportamento indesejado | Se o total de tokens da conversa tiver atingido o orçamento configurado, então o agente não deve fazer nova chamada à API e deve responder com uma mensagem de transferência para um atendente humano. |
| R4 | Estado | Enquanto nenhum orçamento estiver configurado, o agente deve funcionar como antes, sem limite. |
| R5 | Comportamento indesejado | Se o orçamento for atingido no meio de um loop de ferramentas, então o agente deve encerrar o turno com a mensagem de transferência, sem nova chamada à API. |
| R6 | Ubíquo | O orçamento deve ser configurado pela variável de ambiente `LOJA_ORCAMENTO_TOKENS`, e nunca por algo que o modelo ou o cliente escreva. |

## Critérios de aceite

| Critério | Verifica | Teste |
|---|---|---|
| CA1 | R1, R2 | Duas chamadas com usos conhecidos somam exatamente os quatro campos |
| CA2 | R3 | Com orçamento de 300 tokens e chamadas de 200 tokens cada, a segunda pergunta não gera chamada e a resposta fala em atendente humano |
| CA3 | R4 | Sem orçamento, três perguntas geram três chamadas |
| CA4 | R5 | Com orçamento atingido depois de uma chamada que pediu ferramenta, a ferramenta roda, mas não há segunda chamada, e a resposta é a de transferência |
| CA5 | R6 | `LOJA_ORCAMENTO_TOKENS` vazio ou inválido significa sem orçamento |

## Fora do escopo

- Orçamento por cliente ou por dia (exige armazenamento persistente).
- Estimar o custo em reais (depende do modelo e do câmbio).
