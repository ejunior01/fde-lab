---
title: SDD na prática
description: Uma funcionalidade real do agente 03, o orçamento de tokens por conversa, feita do requisito ao teste, com design, tarefas, implementação, prova de que os testes pegam regressões e revisão contra a spec.
modulo: "Módulo 07 · Spec-Driven Development"
modulo_url: /modulo-07/
unidade: Unidade 2 de 2
atualizado: 2026-12-20
---

Esta unidade acompanha uma funcionalidade de verdade do laboratório, do pedido ao teste. Os três artefatos estão em [`specs/001-orcamento-de-tokens`](https://github.com/ejunior01/fde-lab/tree/main/specs/001-orcamento-de-tokens).

## 0. O pedido

> "Quero garantir que nenhuma conversa saia cara demais."

É um pedido típico de cliente: claro na intenção, vago em tudo o mais. Antes de escrever código, há pelo menos cinco perguntas em aberto:

| Pergunta | Por que importa |
|---|---|
| Limite em quê: tokens, reais, número de mensagens? | Reais dependem do modelo e do câmbio |
| Por conversa, por cliente ou por dia? | Por cliente exige armazenamento |
| Contar o quê: entrada, saída, cache? | Com cache, `input_tokens` sozinho subestima (módulo 03) |
| O que acontece ao estourar? | Derrubar a conversa é péssimo para o cliente |
| Quem define o limite? | Se vier da conversa, o cliente pode mudar |

Num projeto real, essas perguntas vão para o cliente. Aqui, as respostas foram: tokens totais, por conversa, todos os campos de uso, transferência para humano, configuração do servidor.

## 1. Requisitos

O [`requirements.md`](https://github.com/ejunior01/fde-lab/blob/main/specs/001-orcamento-de-tokens/requirements.md) começa com o contexto e a história, e depois os requisitos em EARS:

| ID | Tipo | Requisito |
|---|---|---|
| R1 | Ubíquo | O agente deve somar, por conversa, os tokens de entrada sem cache, de gravação de cache, de leitura de cache e de saída de todas as chamadas à API. |
| R3 | Indesejado | Se o total de tokens da conversa tiver atingido o orçamento configurado, então o agente não deve fazer nova chamada à API e deve responder com uma mensagem de transferência para um atendente humano. |
| R4 | Estado | Enquanto nenhum orçamento estiver configurado, o agente deve funcionar como antes, sem limite. |
| R5 | Indesejado | Se o orçamento for atingido no meio de um loop de ferramentas, então o agente deve encerrar o turno com a mensagem de transferência, sem nova chamada à API. |
| R6 | Ubíquo | O orçamento deve ser configurado pela variável de ambiente `LOJA_ORCAMENTO_TOKENS`, e nunca por algo que o modelo ou o cliente escreva. |

Repare em três escolhas:

- **R5 existe por causa do loop.** Sem ele, uma implementação ingênua checaria o orçamento só quando chega uma pergunta nova, e um loop de ferramentas poderia gastar até 8 chamadas acima do limite.
- **R6 é uma regra de segurança**, a mesma do AGENTS.md: o que limita o agente não pode vir do texto da conversa.
- **R4 protege o que já existe.** Funcionalidade nova não pode mudar o comportamento de quem não a ativou.

Cada requisito tem um critério de aceite, e a seção "Fora do escopo" registra o que ficou para depois (orçamento por cliente, custo em reais).

## 2. Design

O [`design.md`](https://github.com/ejunior01/fde-lab/blob/main/specs/001-orcamento-de-tokens/design.md) decide onde o controle mora (no `Agente`, dono do loop), o que muda em cada arquivo e, principalmente, **as decisões e as alternativas descartadas**:

| Decisão | Alternativa descartada | Por quê |
|---|---|---|
| Checar antes da chamada | Checar depois e descartar a resposta | Não gastar tokens com uma resposta jogada fora |
| Orçamento em tokens totais | Em reais | Independe de modelo, câmbio e preço |
| `HttpMessageHandler` falso nos testes | Servidor HTTP simulado | Sem porta, sem processo, roda em qualquer CI |
| Pode passar do teto em uma chamada | Estimar a próxima chamada | A estimativa exigiria contar tokens antes de cada chamada |

A última linha é um **risco aceito e escrito**. Sem o design, essa decisão ficaria implícita no código, e alguém descobriria em produção que o limite "não funciona".

## 3. Tarefas

O [`tasks.md`](https://github.com/ejunior01/fde-lab/blob/main/specs/001-orcamento-de-tokens/tasks.md) quebra o design em nove passos pequenos, cada um ligado aos requisitos:

```markdown
- [x] **T4.** `Agente`: aceitar `long? orcamento`, expor `UsoDaConversa` e
      `UsoPorChamada`, somar o uso de cada chamada. (R1, R2, R4)
- [x] **T5.** `Agente`: antes de cada chamada, se o orçamento foi atingido,
      encerrar o turno com a mensagem de transferência. (R3, R5)
```

A última tarefa é sempre a verificação, com os comandos exatos que o AGENTS.md lista.

## 4. Implementação

A parte central ficou pequena, porque o design já tinha decidido tudo. No loop do `Agente.cs`:

```csharp
for (int volta = 0; volta < MaxVoltas; volta++)
{
    // Checa antes de cada chamada, inclusive no meio de um loop de ferramentas.
    if (OrcamentoAtingido)
    {
        _mensagens.Add(new JsonObject { ["role"] = "assistant", ["content"] = MensagemOrcamento });
        return new(MensagemOrcamento, usadas);
    }

    var (resposta, uso) = await cliente.EnviarAsync(Sistema, _mensagens, Ferramentas.Definicoes);
    _usoPorChamada.Add(uso);
    UsoDaConversa += uso;
    // ...
}
```

E o uso passa a ser lido com os quatro campos, num record:

```csharp
public record Uso(long Entrada, long GravacaoCache, long LeituraCache, long Saida)
{
    public long TotalEntrada => Entrada + GravacaoCache + LeituraCache;
    public long Total => TotalEntrada + Saida;
    public static Uso operator +(Uso a, Uso b) => /* soma campo a campo */;
}
```

Um efeito colateral bom: `TokensEntrada`, que o exemplo já mostrava no fim da conversa, deixou de subestimar a entrada quando há cache. O requisito R1 revelou um erro antigo.

## 5. Verificação

### Os critérios viram testes

Cada critério de aceite virou um caso em `TestesOrcamento.cs`, contra uma API falsa que devolve respostas prontas e conta as chamadas:

```csharp
sealed class ApiFalsa(params JsonObject[] respostas) : HttpMessageHandler
{
    readonly Queue<JsonObject> _fila = new(respostas);
    public int Chamadas { get; private set; }
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct) { /* ... */ }
}
```

O CA4, que verifica o R5, monta exatamente o cenário perigoso: a primeira resposta pede uma ferramenta e já estoura o orçamento.

```csharp
var api = new ApiFalsa(PedeFerramenta("buscar_politicas", ..., new(400, 0, 0, 100)),
                       Texto("nunca", new(1, 0, 0, 1)));
var agente = new Agente(Cliente(api), NovasFerramentas(), orcamento: 500);
var r = await agente.ResponderAsync("qual o prazo de troca?");
// a ferramenta roda, não há segunda chamada, a resposta é a de transferência
```

Resultado:

```
$ dotnet run -- testar-orcamento
OK   CA1 soma os quatro campos de uso
OK   CA2 para de chamar a API ao atingir o orçamento
OK   CA2 resposta de transferência
OK   CA3 sem orçamento não limita
OK   CA4 a ferramenta pedida roda
OK   CA4 não há segunda chamada
OK   CA4 resposta de transferência
OK   CA5 valores inválidos = sem orçamento
Orçamento: tudo certo.
```

### Os testes pegam o erro?

Teste que sempre passa não prova nada. A checagem final foi desligar a linha do orçamento (`if (false && OrcamentoAtingido)`) e rodar de novo:

```
OK   CA1 soma os quatro campos de uso
FALHA CA2 terminou sem exceção -> HTTP 400: {"error":"sem resposta"}
OK   CA3 sem orçamento não limita
OK   CA4 a ferramenta pedida roda
FALHA CA4 não há segunda chamada -> 2 chamadas
FALHA CA4 resposta de transferência -> nunca
OK   CA5 valores inválidos = sem orçamento
Orçamento: 3 falha(s).
```

Os critérios ligados a R3 e R5 falham, e os outros continuam passando, como deveriam. É mutation testing feito à mão, em escala de uma linha.

Essa rodada também mostrou um defeito **no teste**: na primeira versão, a falha do CA2 derrubava o programa com uma exceção, e os critérios seguintes nem rodavam. Cada critério passou a rodar isolado, para o relatório sair completo.

> **Verificação que o agente consegue rodar**
>
> Os testes rodam sem chave e sem rede, então qualquer agente consegue rodá-los antes de dizer que terminou. Por isso o comando entrou no AGENTS.md. A documentação do Claude Code insiste no mesmo ponto: peça **evidência** (o comando e a saída), não só "os testes passaram".
{: .tip }

### Revisão contra a spec

O último passo é uma revisão por alguém que não escreveu o código: uma pessoa ou um subagente que só lê. Um prompt no formato que a documentação do Claude Code sugere:

```
use um subagente para revisar o diff contra specs/001-orcamento-de-tokens:
confira se cada requisito está implementado e se cada critério tem teste,
relate lacunas que afetam a correção e ignore estilo
```

O "ignore estilo" importa: um revisor que precisa encontrar problemas sempre encontra algum, e corrigir tudo leva a abstrações e testes desnecessários.

## O ciclo completo

```
pedido vago
  └─> perguntas ao cliente
        └─> requirements.md (EARS + critérios + fora do escopo)   ← revisão do cliente
              └─> design.md (decisões, alternativas, riscos)      ← revisão técnica
                    └─> tasks.md (passos ligados a requisitos)
                          └─> código
                                └─> testes dos critérios, prova de que pegam regressões
                                      └─> revisão contra a spec
```

## Experimento

> **Para fazer no laboratório**
>
> Escreva a spec `002-limite-de-voltas-configuravel`: hoje `MaxVoltas = 8` é fixo no `Agente`.
>
> 1. Escreva o `requirements.md` com pelo menos um requisito de cada tipo "Indesejado" e "Estado", e a seção "Fora do escopo".
> 2. Escreva o `design.md` com pelo menos uma alternativa descartada.
> 3. Peça a um agente que implemente **só a partir dos três arquivos**, numa sessão nova.
> 4. Desligue a mudança e confirme que os testes falham.
>
> Tente antes de olhar. Uma solução está em [`specs/002-limite-de-voltas-configuravel`](https://github.com/ejunior01/fde-lab/tree/main/specs/002-limite-de-voltas-configuravel), com os testes em `TestesVoltas.cs` (`dotnet run -- testar-voltas`). Com o limite fixo em 8, o CA1 falha.
{: .tip }

## Verificação de conhecimento

<p class="pergunta">1. Por que o requisito R5 é necessário, se o R3 já diz para parar ao atingir o orçamento?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque o R3 pode ser implementado checando só quando chega uma pergunta nova. Num loop de ferramentas, o agente faz várias chamadas para a mesma pergunta, e poderia passar muito do limite. O R5 explicita o cenário e o CA4 o testa.
</details>

<p class="pergunta">2. Todos os testes passaram. Por que desligar a funcionalidade e rodar de novo?</p>
<details markdown="1"><summary>Ver resposta</summary>
Para provar que os testes verificam a funcionalidade. Se continuassem passando com a checagem desligada, não estariam testando nada. Aqui, os critérios de R3 e R5 falharam, e a rodada ainda revelou um defeito no próprio teste.
</details>

<p class="pergunta">3. O design aceita passar do orçamento em até uma chamada. Onde essa decisão precisa aparecer?</p>
<details markdown="1"><summary>Ver resposta</summary>
No design (decisões e riscos) e na documentação de quem usa (o README do exemplo 03). Um risco aceito e não escrito vira bug descoberto em produção.
</details>

## Resumo

- Antes de escrever, liste as perguntas em aberto e leve as respostas ao cliente.
- Requisitos em EARS, com critérios de aceite e fora do escopo.
- O design registra decisões, alternativas e riscos aceitos.
- Critérios viram testes que o agente consegue rodar sozinho.
- Prove que os testes pegam a regressão, e revise o resultado contra a spec.

## Referências

- Código: [specs/001-orcamento-de-tokens](https://github.com/ejunior01/fde-lab/tree/main/specs/001-orcamento-de-tokens), [Agente.cs](https://github.com/ejunior01/fde-lab/blob/main/03-agente-dotnet/Agente.cs) e [TestesOrcamento.cs](https://github.com/ejunior01/fde-lab/blob/main/03-agente-dotnet/TestesOrcamento.cs).
- Anthropic. [Best practices for Claude Code](https://code.claude.com/docs/en/best-practices). Entrevista para gerar a spec, verificação com evidência e revisor.
- Kiro. [Feature specs](https://kiro.dev/docs/specs/feature-specs/).
- Böckeler, B. [Understanding Spec-Driven-Development](https://martinfowler.com/articles/exploring-gen-ai/sdd-3-tools.html).
