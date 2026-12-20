# Requisitos: limite de voltas configurável

## Contexto

O agente do exemplo 03 para depois de 8 voltas (`MaxVoltas = 8`, fixo no código). Uma volta é uma chamada ao modelo dentro de uma mesma pergunta. Clientes diferentes precisam de limites diferentes: um atendimento simples resolve em 2 ou 3 voltas, e um fluxo com várias consultas pode precisar de mais. Hoje, mudar o limite exige recompilar.

## História

Como **operador do atendimento**, quero **configurar o número máximo de voltas por pergunta**, para **ajustar o limite ao fluxo de cada cliente** sem recompilar e sem deixar o agente em loop.

## Requisitos (EARS)

| ID | Tipo | Requisito |
|---|---|---|
| R1 | Ubíquo | O agente deve fazer no máximo N chamadas ao modelo por pergunta, sendo N o limite configurado. |
| R2 | Ubíquo | O limite deve ser configurado pela variável de ambiente `LOJA_MAX_VOLTAS`, e nunca por algo que o modelo ou o cliente escreva. |
| R3 | Estado | Enquanto `LOJA_MAX_VOLTAS` não estiver definida, o agente deve usar o limite de 8 voltas. |
| R4 | Indesejado | Se `LOJA_MAX_VOLTAS` não for um inteiro entre 1 e 20, então o agente deve usar o limite de 8 voltas e avisar no stderr. |
| R5 | Indesejado | Se o agente atingir o limite sem resposta final, então deve encerrar o turno com a mensagem de transferência para um atendente humano, sem nova chamada ao modelo. |
| R6 | Evento | Quando o limite for atingido, o agente deve registrar no log o número de voltas e as ferramentas usadas. |
| R7 | Ubíquo | O limite de voltas e o orçamento de tokens (spec 001) devem valer juntos: o que for atingido primeiro encerra o turno. |

## Critérios de aceite

| Critério | Verifica | Teste |
|---|---|---|
| CA1 | R1, R5 | Com limite 3 e um modelo que sempre pede ferramenta, há exatamente 3 chamadas e a resposta é a de transferência |
| CA2 | R1 | Com limite 3 e resposta final na 3ª chamada, a resposta é a do modelo, não a de transferência |
| CA3 | R3, R4 | Ausente, vazio, `abc`, `0`, `21` e `-1` dão 8; `1`, `5` e `20` são aceitos |
| CA4 | R6 | Ao atingir o limite, o log registra as voltas e as ferramentas |
| CA5 | R7 | Com orçamento atingido antes do limite de voltas, quem encerra é o orçamento |
| CA6 | R2 | Nenhum argumento de ferramenta muda o limite (garantido pelo design: o limite só existe no construtor) |

## Fora do escopo

- Limite por cliente ou por canal (cada processo tem um limite).
- Mudar o limite durante a conversa.
