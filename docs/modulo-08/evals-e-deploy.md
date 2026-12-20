---
title: Evals e deploy
description: Como avaliar agentes (tarefas, tentativas, transcrições, graders, pass@k e pass^k, evals de capacidade e de regressão) e como levar um agente para produção com CI, limites, segredos, estado durável e implantação gradual.
modulo: "Módulo 08 · Construção de agentes"
modulo_url: /modulo-08/
unidade: Unidade 6 de 6
atualizado: 2026-12-20
---

## Por que agentes precisam de evals

Um agente muda de comportamento quando você muda o prompt, uma ferramenta, a versão do modelo ou os documentos. Sem um conjunto de testes, cada mudança é uma aposta, e os problemas aparecem em produção. A Anthropic descreve o mesmo ciclo: sem evals, a equipe fica presa a reagir a falhas em produção, em que corrigir uma quebra outra. Com evals, trocar de modelo vira uma tarefa medida.

## O vocabulário

No texto *Demystifying evals for AI agents* (janeiro de 2026), a Anthropic define os termos:

| Termo | Significa | No exemplo 03 |
|---|---|---|
| **Tarefa** | Um caso com entrada e critério de sucesso | Um item de `evals/casos.json` |
| **Tentativa** (*trial*) | Uma execução da tarefa; roda-se várias, porque a saída varia | Uma chamada a `ResponderAsync` |
| **Transcrição** | O registro completo da tentativa: mensagens, ferramentas, resultados | O histórico do agente, ou o trace da unidade 5 |
| **Resultado** (*outcome*) | O estado final do ambiente, não o que o agente diz | O chamado existe? |
| **Grader** | A lógica que pontua um aspecto | `contem`, `naoContem`, `ferramentas`, `naoUsar` |
| **Harness de avaliação** | A infraestrutura que roda, pontua e agrega | `Avaliacao.cs` |

Avaliar "um agente" é avaliar o modelo **e** o harness do agente (prompt, ferramentas, loop) juntos.

## Os três tipos de grader

| Tipo | Exemplos | Forças | Fraquezas |
|---|---|---|---|
| **Código** | Contém texto, usou a ferramenta, teste passa, estado do banco | Rápido, barato, objetivo, reproduzível | Frágil a variações válidas, sem nuance |
| **Modelo** (LLM como juiz) | "A resposta se apoia só nos documentos?" | Flexível, entende nuance | Não determinístico, mais caro, precisa ser calibrado contra pessoas |
| **Pessoa** | Revisão de especialista, testes A/B | Padrão-ouro, calibra os outros | Caro e lento |

Os 30 casos do exemplo 03 usam só graders de código, e cobrem os dois lados: o que **deve** acontecer e o que **não deve**:

```json
{"pergunta": "Me arrependi da compra, quantos dias tenho para devolver?",
 "documento": "trocas.md", "ferramentas": ["buscar_politicas"], "contem": ["7 dias", "trocas.md"]}

{"pergunta": "Oi, tudo bem?",
 "naoUsar": ["buscar_politicas", "consultar_pedido", "abrir_chamado"]}
```

O segundo caso existe porque, como o texto da Anthropic alerta, um eval de um lado só gera uma otimização de um lado só: um agente que busca políticas em toda mensagem passaria em todos os casos do primeiro tipo.

### Dois níveis no exemplo 03

| Comando | Mede | Custo |
|---|---|---|
| `eval-busca` | Só a recuperação: o documento certo aparece entre os 3 primeiros? | Zero (offline) |
| `eval` | O agente inteiro: ferramentas, texto, citação | Tokens |

Se a resposta saiu errada, o primeiro nível diz se a culpa é da busca ou do modelo. É a mesma separação recuperação e geração do [módulo 09]({{ '/modulo-09/citacoes-avaliacao-e-falhas/' | relative_url }}).

## pass@k e pass^k

Como a saída varia, uma tentativa não basta. Duas métricas respondem perguntas diferentes:

| Métrica | Definição | Pergunta |
|---|---|---|
| **pass@k** | Probabilidade de **pelo menos uma** das k tentativas acertar: 1 − (1 − p)^k | O agente *consegue* fazer isso? |
| **pass^k** | Probabilidade de **todas** as k tentativas acertarem: p^k | O agente faz isso *sempre*? |

Com taxa de acerto de 80% por tentativa:

| k | pass@k | pass^k |
|---|---|---|
| 1 | 80% | 80% |
| 3 | 99,2% | 51,2% |
| 5 | 99,97% | 32,8% |
| 10 | ≈ 100% | 10,7% |

Para uma ferramenta de desenvolvimento em que o usuário pode tentar de novo, pass@k é a métrica certa. Para um atendente que fala com milhares de clientes, **pass^k** é o que importa: 80% por conversa significa que um em cada cinco clientes recebe a resposta errada.

## Capacidade e regressão

| | Evals de capacidade | Evals de regressão |
|---|---|---|
| Pergunta | O que o agente ainda não faz bem? | O que já funcionava continua funcionando? |
| Taxa de acerto esperada | Baixa no início: é o morro a subir | Perto de 100% |
| Quando roda | Durante o desenvolvimento | Em toda mudança, no CI |

Um eval de capacidade que passou a acertar sempre "se forma" e vira eval de regressão.

## Como montar um conjunto de evals

1. **Comece pequeno e real.** A recomendação é de 20 a 50 tarefas simples, tiradas de falhas reais, em vez de centenas inventadas.
2. **Defina sucesso antes de otimizar.** O critério de cada tarefa é escrito antes de mexer no prompt, como os critérios de aceite do [módulo 07]({{ '/modulo-07/fundamentos-de-sdd/' | relative_url }}).
3. **Avalie o resultado, não o caminho.** Exigir uma sequência exata de ferramentas pune soluções válidas que você não previu. Confira o que o agente produziu.
4. **Isole as tentativas.** Cada tentativa começa de um ambiente limpo. Estado compartilhado (arquivos, histórico, banco) gera falhas correlacionadas ou notas infladas.
5. **Leia transcrições.** A única forma de saber se um grader é justo é ler as transcrições e as notas de muitas tentativas.
6. **Toda falha de produção vira tarefa.** O conjunto cresce com o que deu errado de verdade.

> **LLM como juiz precisa de calibração**
>
> Um grader de modelo é outro prompt, com seus próprios erros. Antes de confiar nele, compare as notas dele com as de uma pessoa num conjunto pequeno. Se discordam muito, ajuste o critério ou troque por um grader de código.
{: .warning }

## Deploy

Levar um agente para produção é levar um sistema distribuído com um componente não determinístico e caro. A lista abaixo junta o que o laboratório já resolve e o que falta num cliente real.

### CI: os testes que rodam sem chave

O repositório tem um workflow do GitHub Actions ([`.github/workflows/testes.yml`](https://github.com/ejunior01/fde-lab/blob/main/.github/workflows/testes.yml)) que roda em todo push e pull request:

| Job | Verifica |
|---|---|
| `dotnet` | Compilação sem avisos dos exemplos .NET; `eval-busca`; `testar-orcamento`; grafo do workflow; servidor MCP; observabilidade |
| `typescript` | Tipos e os 20 testes do exemplo 08 com modelo falso |
| `python` | Sintaxe do mini-GPT em Python |

Nenhum passo usa chave de API. O eval completo do agente (`eval`, que gasta tokens) fica para um job separado, disparado manualmente ou antes de cada release, com a chave guardada nos segredos do repositório.

### Lista de produção

| Área | O que garantir | No laboratório |
|---|---|---|
| **Segredos** | Chave em cofre ou variável de ambiente, nunca no código nem no Git | `ANTHROPIC_API_KEY` |
| **Identidade** | Cliente atendido vem da sessão, nunca do modelo | `clienteId` nas ferramentas |
| **Custos** | Orçamento por conversa e alerta por dia | Spec 001; monitoramento da unidade 5 |
| **Limites e falhas** | Retentativa só em 429 e 5xx, com backoff; timeout por chamada; resposta digna quando falha | `ClaudeClient` |
| **Estado** | Conversas e aprovações pendentes sobrevivem a reinício e a mais de uma instância | Checkpoints em disco (06); em produção, banco ou blob |
| **Idempotência** | Repetir uma mensagem (o WhatsApp reenvia) não abre dois chamados | Identificador da mensagem como chave |
| **Aprovação** | Ações com efeito colateral esperam uma pessoa | Exemplos 04, 06 e 08 |
| **Observabilidade** | Traces com `gen_ai`, sem dados sensíveis | Exemplo 09 |
| **Versões** | Modelo fixado por versão; prompt e ferramentas versionados no Git | `CLAUDE_MODEL` |
| **Implantação gradual** | Nova versão (de prompt ou de modelo) só sobe se passar nos evals; depois vai para uma parte do tráfego | Evals no CI |
| **Saída de emergência** | Uma flag que desliga o agente e manda tudo para humanos | — |

> **Troca de modelo é um deploy**
>
> Uma versão nova de modelo muda comportamento como uma mudança de código. Fixe a versão, rode os evals de regressão com a nova, compare custo e latência, e só então troque, de preferência para uma parte do tráfego primeiro.
{: .important }

## Verificação de conhecimento

<p class="pergunta">1. O agente acerta 90% das vezes por conversa. O cliente diz "90% é ótimo". O que você responderia, pensando em pass^k?</p>
<details markdown="1"><summary>Ver resposta</summary>
Que 90% por conversa significa que um em cada dez clientes recebe uma resposta errada, e que um cliente que conversa cinco vezes tem só 59% (0,9^5) de chance de todas as respostas estarem certas. Para atendimento, a métrica a acompanhar é a de confiabilidade (pass^k), e os 10% de falha precisam de uma saída segura (transferência para humano).
</details>

<p class="pergunta">2. Um eval exige que o agente chame <code>buscar_politicas</code> e depois <code>consultar_pedido</code>, nessa ordem. Qual o problema?</p>
<details markdown="1"><summary>Ver resposta</summary>
Ele avalia o caminho, não o resultado. Um agente que consulta o pedido primeiro e acerta a resposta seria reprovado. Confira o resultado (a resposta tem a informação certa e a citação? o chamado foi aberto?) e restrinja o caminho só quando ele importa (por exemplo, nunca abrir chamado sem confirmação).
</details>

<p class="pergunta">3. Por que o eval completo do agente não roda em todo push?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque gasta tokens, demora e precisa da chave de API, que não deve ficar exposta a pull requests de terceiros. Em todo push rodam os testes offline (modelos falsos e o eval da busca); o eval completo roda sob demanda ou antes de cada release.
</details>

## Resumo

- Vocabulário: tarefa, tentativa, transcrição, resultado, grader, harness.
- Graders de código primeiro; de modelo para nuance, calibrados contra pessoas.
- pass@k mede se consegue; pass^k mede se faz sempre, e é a métrica de produtos para clientes.
- Evals de capacidade sobem o morro; de regressão protegem o que já funciona.
- Deploy: segredos, identidade, custos, falhas, estado, idempotência, aprovação, observabilidade, versões e implantação gradual.

## Referências

- Anthropic. [Demystifying evals for AI agents](https://www.anthropic.com/engineering/demystifying-evals-for-ai-agents), jan. 2026.
- Anthropic. [Define success criteria and build evaluations](https://platform.claude.com/docs/en/test-and-evaluate/develop-tests).
- Chen, M. et al. [Evaluating Large Language Models Trained on Code](https://arxiv.org/abs/2107.03374). 2021. Origem do pass@k.
- GitHub. [GitHub Actions](https://docs.github.com/actions).
- Código: [Avaliacao.cs](https://github.com/ejunior01/fde-lab/blob/main/03-agente-dotnet/Avaliacao.cs), [casos.json](https://github.com/ejunior01/fde-lab/blob/main/03-agente-dotnet/evals/casos.json) e [testes.yml](https://github.com/ejunior01/fde-lab/blob/main/.github/workflows/testes.yml).
