# 03 · Agente de atendimento em .NET

Agente da fictícia Loja Aurora, com tool use, RAG e evals. HTTP puro, sem NuGet, para o funcionamento ficar visível.

## Rodar

Sem chave de API:

```bash
dotnet run -- busca "quanto tempo para devolver"
dotnet run -- eval-busca
dotnet run -- testar-orcamento               # orçamento de tokens contra uma API falsa
dotnet run -- testar-voltas                  # limite de voltas contra uma API falsa
```

Com chave de API:

```bash
export ANTHROPIC_API_KEY="sua-chave"        # PowerShell: $env:ANTHROPIC_API_KEY="sua-chave"
dotnet run                                  # conversa
dotnet run -- eval                          # roda os 30 casos (consome tokens)
```

O modelo padrão é `claude-haiku-5-5`. Para trocar, defina `CLAUDE_MODEL`. Nunca faça commit da chave.

### Orçamento de tokens por conversa

`LOJA_ORCAMENTO_TOKENS=50000` limita a conversa a 50 mil tokens (entrada, cache e saída somados). Ao atingir o teto, o agente não chama mais a API e passa o cliente para um atendente humano. A checagem acontece antes de cada chamada, então o total pode passar do teto em até uma chamada. Sem a variável (ou com um valor inválido), não há limite.

Essa funcionalidade foi feita com spec-driven development: veja [`specs/001-orcamento-de-tokens`](../specs/001-orcamento-de-tokens/).

### Limite de voltas por pergunta

`LOJA_MAX_VOLTAS=5` limita as chamadas ao modelo por pergunta (de 1 a 20; o padrão é 8). Ao atingir o limite, o agente transfere para um atendente humano e registra no log as voltas e as ferramentas usadas. Valor inválido usa o padrão e avisa no stderr. Com ferramentas, o mínimo útil é 2: uma chamada para pedir a ferramenta e outra para responder. Veja [`specs/002-limite-de-voltas-configuravel`](../specs/002-limite-de-voltas-configuravel/).

## Como funciona

```
pergunta -> modelo -> pediu ferramenta? -- não --> resposta
              ^              |
              |             sim
              +-- resultado -+   (máximo de 8 voltas)
```

| Arquivo | Papel |
|---|---|
| `Agente.cs` | O loop. Comece por aqui. |
| `Ferramentas.cs` | O que o agente pode fazer, com validação e autorização |
| `BuscaBm25.cs` | RAG: corta os documentos em seções e busca por palavras |
| `ClaudeClient.cs` | Chamada HTTP com retry e contagem de uso |
| `Configuracao.cs` | Leitura de `LOJA_ORCAMENTO_TOKENS` e `LOJA_MAX_VOLTAS` |
| `ApiFalsa.cs` | API falsa e respostas prontas para os testes |
| `TestesOrcamento.cs` e `TestesVoltas.cs` | Critérios de aceite das specs 001 e 002 |
| `Avaliacao.cs` e `evals/casos.json` | Medição de qualidade |

## Decisões que importam em um cliente real

- **Autorização no código, não no prompt.** O cliente logado vem da sessão. O pedido 2001 é de outra pessoa, e nenhum prompt consegue mostrá-lo.
- **Ação com efeito colateral pede confirmação** (`abrir_chamado`).
- **Erro de ferramenta volta para o modelo** com `is_error`, e ele se corrige.
- **Dois níveis de eval.** Se a resposta saiu errada, `eval-busca` diz se a culpa é da busca ou do modelo.

## Próximos passos

1. Trocar o array de pedidos por um banco de verdade.
2. Somar embeddings à busca, para achar sinônimos.
3. Colocar atrás de um webhook do WhatsApp.
