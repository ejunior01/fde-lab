---
title: Escrevendo e mantendo regras
description: O que colocar num arquivo de instrução, regras de arquitetura, código, qualidade e verificação, como evitar sobrecarga de contexto e como manter as regras vivas.
modulo: "Módulo 04 · Rules"
modulo_url: /modulo-04/
unidade: Unidade 2 de 2
atualizado: 2026-12-20
---

Um arquivo de instrução bom é curto, específico e acionável. Esta unidade usa o [`AGENTS.md` do fde-lab](https://github.com/ejunior01/fde-lab/blob/main/AGENTS.md) como caso de estudo.

## O teste de cada linha

Antes de escrever uma linha, pergunte: **o agente consegue agir com isso, e erraria sem isso?**

| Não passa | Passa |
|---|---|
| "Escreva código limpo e siga boas práticas" | "C#: `Nullable` ligado, primary constructors, records para dados" |
| "Teste bem antes de concluir" | "`cd 07-mcp-servidor && dotnet run -- testar` deve terminar com 'Tudo certo.'" |
| "Cuidado com segurança" | "Identidade do cliente vem da configuração, nunca de argumento que o modelo preenche" |
| "O projeto usa .NET" | "`04` a `06`: .NET 10, pacotes `Microsoft.Agents.AI*` 1.29.0" |

A primeira coluna é o que o modelo já assumiria. A segunda é o que ele não tem como adivinhar.

## O que colocar

### 1. Comandos

Build, teste, lint e execução, com a forma exata e o resultado esperado. É a parte de maior retorno: sem ela, o agente tenta adivinhar ou procura.

```markdown
## Comandos
- Build de um exemplo .NET: `cd <pasta> && dotnet build`
- Testes que rodam sem chave de API:
  - `cd 03-agente-dotnet && dotnet run -- eval-busca` (deve dar 20/20)
```

### 2. Arquitetura e armadilhas

Não descreva o óbvio que a estrutura de pastas já mostra. Descreva o que **não é visível** e causa erro:

```markdown
- `03`: `BuscaBm25.cs`, `Avaliacao.cs`, `dados/` e `evals/` são **compartilhados**
  pelos exemplos 04 a 07 via `<Compile Include>`. Mudou algo ali, recompile 03 a 07.
```

Sem essa linha, um agente que altera o `BuscaBm25.cs` compila só o 03 e quebra o 05 sem perceber.

### 3. Convenções de código

As que o agente erraria: idioma do código, padrões do time, decisões que contrariam o padrão comum. No fde-lab, "código e comentários em português do Brasil" é essencial, porque o padrão dos modelos é escrever em inglês.

### 4. Qualidade, testes e verificação

O que precisa ser verdade antes de o agente dizer que terminou:

```markdown
## Verificação antes de concluir
- Todo exemplo alterado compila sem erros e sem avisos novos.
- Os testes offline acima continuam passando.
- Páginas novas em `docs/` geram o site sem links quebrados.
```

> **Verificável vence descritivo**
>
> "Garanta a qualidade" não diz o que fazer. "Rode X e confira Y" diz. Quanto mais as regras apontarem para comandos com resultado observável, mais o agente consegue se autocorrigir.
{: .tip }

### 5. Segurança e limites

Arquivos e caminhos que não podem ser tocados, segredos, ambientes. Lembre a [unidade anterior]({{ '/modulo-04/arquivos-de-instrucao/' | relative_url }}#regras-por-caminho): o que não pode falhar vai para um hook ou para o CI, e a instrução serve de explicação.

## O que deixar de fora

| Deixe de fora | Por quê | Onde colocar |
|---|---|---|
| Documentação longa de módulos | Ocupa contexto em toda sessão | Arquivos que o agente lê quando precisa, ou uma skill |
| Procedimentos de tarefas raras | Só servem às vezes | Skills (módulo 05) |
| Regras de um tipo de arquivo | Irrelevantes no resto do tempo | Regras por caminho |
| Estado do trabalho ("estou refatorando X") | Envelhece em dias | Notas da tarefa, issue |
| Informação duplicada de outro arquivo | Diverge com o tempo | Importar ou apontar |
| Segredos | Vão para o Git e para o modelo | Variáveis de ambiente, cofre |

### Sobrecarga de contexto

Tudo o que está no arquivo raiz entra em **toda** sessão, em toda chamada. Um CLAUDE.md de 2 mil linhas gasta contexto antes de o trabalho começar, e o efeito do [módulo 03]({{ '/modulo-03/anatomia-e-selecao-de-contexto/' | relative_url }}) se aplica: instruções demais diluem as importantes.

Estratégias:

1. **Raiz curta e universal.** Comandos, armadilhas e convenções que valem para tudo.
2. **Específico vai para perto do uso:** arquivos em subpastas ou regras por caminho.
3. **Procedimentos viram skills:** carregados só quando a tarefa pede.
4. **Aponte em vez de copiar:** "o formato das aulas está em `.claude/skills/nova-aula/references/formato.md`".

O AGENTS.md do fde-lab tem cerca de 40 linhas. O formato das aulas, mais detalhado, ficou numa skill.

## Manutenção e evolução

Arquivos de instrução são código: envelhecem, conflitam e quebram.

| Prática | Como |
|---|---|
| **Versionar e revisar** | Mudanças em AGENTS.md passam por pull request, como código |
| **Crescer por falha observada** | Quando o agente erra algo que uma linha resolveria, acrescente a linha, igual à recomendação de prompt do módulo 03 |
| **Podar** | Remova regras que o modelo já segue sozinho e regras de partes do código que não existem mais |
| **Atualizar com o código** | Comando mudou? Atualize no mesmo PR. Regra desatualizada é pior que nenhuma |
| **Sem conflitos** | Duas regras que se contradizem fazem o agente escolher de forma imprevisível |
| **Medir** | Tarefas de teste recorrentes (por exemplo, "adicione um caso de eval") mostram se uma mudança nas regras ajudou ou atrapalhou |

> **Arquivos de instrução são uma superfície de ataque**
>
> Um AGENTS.md ou CLAUDE.md que veio de um repositório de terceiros é texto que o agente vai seguir. Revise antes de rodar um agente com permissões amplas num repositório que você não conhece. Pelo mesmo motivo, o Claude Code pede aprovação na primeira vez que um projeto importa arquivos externos.
{: .warning }

## Experimento

> **Para fazer num projeto seu**
>
> 1. Peça a um agente uma tarefa pequena e típica do projeto **sem** arquivo de instrução. Anote cada erro e cada pergunta que ele precisou fazer.
> 2. Escreva um AGENTS.md com no máximo 40 linhas, cobrindo só o que causou esses erros.
> 3. Repita a mesma tarefa numa sessão nova e compare.
{: .tip }

## Verificação de conhecimento

<p class="pergunta">1. O CLAUDE.md de um cliente tem 1.500 linhas, incluindo a documentação de cada endpoint. O que você faria?</p>
<details markdown="1"><summary>Ver resposta</summary>
Reduziria a raiz ao que é universal (comandos, armadilhas, convenções), moveria a documentação dos endpoints para arquivos que o agente lê sob demanda ou para regras por caminho na pasta da API, e transformaria procedimentos recorrentes em skills. Hoje, essas 1.500 linhas entram em toda chamada.
</details>

<p class="pergunta">2. Qual destas linhas vale mais num AGENTS.md: "use boas práticas de testes" ou "rode <code>dotnet test --filter Category!=Integracao</code>; os testes de integração precisam do Docker"?</p>
<details markdown="1"><summary>Ver resposta</summary>
A segunda: é acionável, diz o comando exato e explica uma armadilha (os testes de integração dependem do Docker) que o agente não teria como adivinhar. A primeira não muda nada no comportamento.
</details>

<p class="pergunta">3. O agente sempre esquece de recompilar o exemplo 05 depois de mexer no <code>BuscaBm25.cs</code>. Como resolver com regras?</p>
<details markdown="1"><summary>Ver resposta</summary>
Explicitando a dependência invisível no AGENTS.md ("arquivo compartilhado pelos exemplos 04 a 07; recompile todos") e colocando na seção de verificação a compilação dos exemplos afetados. É exatamente a linha que o AGENTS.md do fde-lab tem.
</details>

## Resumo

- Cada linha precisa ser acionável e evitar um erro real.
- Priorize comandos, armadilhas invisíveis, convenções não óbvias e verificação.
- Raiz curta. O específico vai para perto do uso, e procedimentos viram skills.
- Trate as regras como código: revise, pode, atualize junto e meça.

## Referências

- [agents.md](https://agents.md/).
- Anthropic. [How Claude remembers your project](https://code.claude.com/docs/en/memory).
- Anthropic. [Effective context engineering for AI agents](https://www.anthropic.com/engineering/effective-context-engineering-for-ai-agents).
- Código: [AGENTS.md](https://github.com/ejunior01/fde-lab/blob/main/AGENTS.md) e [CLAUDE.md](https://github.com/ejunior01/fde-lab/blob/main/CLAUDE.md) do fde-lab.
