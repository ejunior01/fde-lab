---
title: Arquivos de instrução e hierarquia
description: AGENTS.md, CLAUDE.md, regras do Cursor e instruções do GitHub Copilot, quem lê cada formato, escopos, precedência, importações e regras por caminho.
modulo: "Módulo 04 · Rules"
modulo_url: /modulo-04/
unidade: Unidade 1 de 2
atualizado: 2026-12-20
---

Cada ferramenta de agente de código nasceu com o próprio arquivo de instrução. O ecossistema está convergindo, mas ainda convive com vários formatos. Esta unidade organiza quem lê o quê e como as instruções se combinam.

## AGENTS.md: o formato aberto

O **AGENTS.md** é um formato aberto, em Markdown puro, sem campos obrigatórios: um "README para agentes". Foi lançado pela OpenAI em agosto de 2025, doado em dezembro de 2025 à Agentic AI Foundation, sob a Linux Foundation, e é usado por mais de 60 mil projetos de código aberto.

A ideia é separar o que o agente precisa (comandos de build e teste, convenções, cuidados de segurança, passos de deploy) do README, que é escrito para pessoas.

### Arquivos aninhados e precedência

Em monorepos, cada pacote pode ter o próprio AGENTS.md. A regra de precedência do padrão:

1. O que o usuário pede no chat vale mais que qualquer arquivo.
2. O AGENTS.md **mais próximo** do arquivo sendo editado vale mais que os de cima.
3. O da raiz vale para o resto do projeto.

O próprio repositório principal da OpenAI usa dezenas de AGENTS.md espalhados pelos subprojetos.

> **A precedência real depende da ferramenta**
>
> O padrão fixa a regra do "mais próximo vence", mas cada ferramenta decide como combina arquivos de nomes diferentes e como trata conflitos. Algumas concatenam todos os arquivos do caminho. Teste na ferramenta que o cliente usa.
{: .note }

## Quem lê o quê

| Ferramenta | Instruções do projeto | Instruções direcionadas |
|---|---|---|
| **Claude Code** | `CLAUDE.md` ou `.claude/CLAUDE.md` | Arquivos `.md` em `.claude/rules/`, opcionalmente com `paths` |
| **OpenAI Codex** | `AGENTS.md` | AGENTS.md ao longo do caminho até a pasta de trabalho |
| **GitHub Copilot** | `.github/copilot-instructions.md` ou `AGENTS.md` | `.github/instructions/**/*.instructions.md` com `applyTo`, ou AGENTS.md aninhados |
| **Cursor** | `AGENTS.md` | `.cursor/rules/*.mdc` com `description`, `globs` e `alwaysApply` |

O Copilot também reconhece `CLAUDE.md` e `GEMINI.md` em várias superfícies.

### Um arquivo de verdade, vários formatos

O Claude Code lê `CLAUDE.md`, e a maioria das outras ferramentas lê `AGENTS.md`. A forma mais comum de manter uma única fonte é fazer o CLAUDE.md **importar** o AGENTS.md. É o que o fde-lab faz:

```markdown
@AGENTS.md

## Específico do Claude Code

- Para criar ou alterar uma aula do site, use a skill `nova-aula`.
```

## Claude Code em detalhe

### Os escopos

Os arquivos são carregados do escopo mais amplo para o mais específico. O mais específico vem por último e prevalece:

| Escopo | Onde fica | Compartilhado com |
|---|---|---|
| Política gerenciada | Pasta do sistema, distribuída pela TI (por exemplo `/etc/claude-code/CLAUDE.md` no Linux) | Toda a organização |
| Usuário | `~/.claude/CLAUDE.md` | Só você, em todos os projetos |
| Projeto | `CLAUDE.md` ou `.claude/CLAUDE.md` no repositório | O time, pelo Git |
| Local | `CLAUDE.local.md` na raiz, fora do Git | Só você, neste projeto |

Os arquivos CLAUDE.md nas pastas acima da pasta de trabalho são carregados inteiros no início da sessão.

### Importações

Qualquer arquivo de memória pode incluir outro com `@caminho`:

```markdown
Veja @README para a visão geral e @package.json para os comandos.
- fluxo de git: @docs/git-instructions.md
```

Detalhes que importam:

- Caminhos relativos e absolutos funcionam. Dentro de blocos de código e trechos entre crases, `@` não importa nada: escreva `` `@README.md` `` para citar sem importar.
- Na primeira vez que um projeto importa arquivos externos, o Claude Code pede aprovação, para proteger você de arquivos que outras pessoas colocaram no repositório.
- **Importar não economiza contexto:** os arquivos importados são carregados junto com o CLAUDE.md que os importa. Importações organizam, não reduzem.

### Regras por caminho

Arquivos em `.claude/rules/` são carregados como instruções. Sem front matter, entram em toda sessão. Com o campo `paths`, só entram quando o trabalho toca arquivos que casam com o padrão:

```markdown
---
paths:
  - "src/api/**/*.cs"
---
# Regras de API
- Toda rota valida a entrada antes da regra de negócio.
- Erros voltam como ProblemDetails.
```

Use pastas com CLAUDE.md próprio quando a regra vale para **uma pasta inteira**, e `.claude/rules/` com `paths` quando vale para **um tipo de arquivo** espalhado pelo projeto (testes, migrações, Terraform).

> **Instrução não é garantia**
>
> O Claude Code trata o CLAUDE.md como **contexto**, não como configuração obrigatória. Para bloquear uma ação independentemente do que o modelo decidir (por exemplo, nunca rodar `git push --force`), use um *hook* `PreToolUse`, que é código executado antes da ferramenta.
{: .important }

## Cursor: quatro tipos de regra

Regras de projeto ficam em `.cursor/rules/`, em arquivos `.mdc` com front matter. A combinação dos três campos define o tipo:

| `alwaysApply` | `globs` | `description` | Tipo | Quando entra |
|---|---|---|---|---|
| `true` | — | — | Sempre | Em toda conversa |
| `false` | preenchido | — | Por arquivo | Quando um arquivo que casa com o padrão está em uso |
| `false` | — | preenchido | Decidida pelo agente | Quando o agente julga, pela descrição, que a regra é relevante |
| `false` | — | — | Manual | Só quando você a menciona com `@nome-da-regra` |

Um arquivo `.md` comum dentro de `.cursor/rules/` é ignorado, por não ter front matter. Para Markdown puro, o Cursor recomenda o AGENTS.md.

## GitHub Copilot

- **Instruções do repositório:** `.github/copilot-instructions.md`, aplicadas a todas as requisições.
- **Instruções por caminho:** arquivos `NOME.instructions.md` em `.github/instructions/`, com `applyTo` no front matter (por exemplo `applyTo: "tests/**/*.cs"`).
- **Instruções de agente:** `AGENTS.md`, `CLAUDE.md` ou `GEMINI.md`.

Se o AGENTS.md e o `copilot-instructions.md` existem na raiz, os dois são usados. A documentação avisa que, quando instruções conflitam, a escolha do Copilot entre elas não é determinística: evite conflitos em vez de contar com uma ordem.

## Mapa de decisão

| Você quer | Use |
|---|---|
| Uma fonte para todas as ferramentas | `AGENTS.md` na raiz |
| Que o Claude Code leia a mesma fonte | `CLAUDE.md` com `@AGENTS.md` |
| Preferências só suas, fora do Git | `CLAUDE.local.md` ou `~/.claude/CLAUDE.md` |
| Regras para uma pasta (um pacote do monorepo) | AGENTS.md ou CLAUDE.md dentro da pasta |
| Regras para um tipo de arquivo | `.claude/rules/` com `paths`, `.instructions.md` com `applyTo` ou `.mdc` com `globs` |
| Uma proibição que não pode falhar | Hook, permissão ou validação no CI, não uma instrução |

## Verificação de conhecimento

<p class="pergunta">1. O time usa Claude Code, Codex e Copilot. Como manter as instruções sem duplicar?</p>
<details markdown="1"><summary>Ver resposta</summary>
Um `AGENTS.md` na raiz como fonte única, que Codex e Copilot leem, e um `CLAUDE.md` que importa o AGENTS.md com `@AGENTS.md`, mais o que for específico do Claude Code.
</details>

<p class="pergunta">2. Você moveu metade do CLAUDE.md para arquivos importados com <code>@</code>, esperando gastar menos contexto. Funcionou?</p>
<details markdown="1"><summary>Ver resposta</summary>
Não. Arquivos importados são carregados junto com o CLAUDE.md, então o custo é o mesmo. Para carregar algo só quando necessário, use regras com `paths`, arquivos em subpastas ou skills (módulo 05).
</details>

<p class="pergunta">3. Seu CLAUDE.md diz "nunca altere arquivos em <code>migrations/</code>", e o agente alterou um mesmo assim. Qual a solução robusta?</p>
<details markdown="1"><summary>Ver resposta</summary>
Instruções são contexto, não garantia. Para uma proibição, use um hook `PreToolUse` que bloqueie edições nesse caminho, ou regras de permissão, e reforce no CI (um teste que falha se uma migração aplicada for alterada).
</details>

## Resumo

- AGENTS.md é o formato aberto e mais suportado. CLAUDE.md pode importá-lo.
- Instruções se combinam do escopo mais amplo ao mais específico. O mais próximo prevalece.
- Importações organizam, mas não economizam contexto.
- Regras por caminho carregam só quando necessárias: `paths`, `applyTo` ou `globs`.
- Instrução não é garantia: proibições críticas pedem hooks, permissões ou CI.

## Referências

- [agents.md](https://agents.md/). O formato AGENTS.md.
- Anthropic. [How Claude remembers your project](https://code.claude.com/docs/en/memory). CLAUDE.md, escopos, importações e regras.
- Cursor. [Rules](https://cursor.com/docs/context/rules).
- GitHub. [Adding custom instructions for GitHub Copilot CLI](https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/add-custom-instructions) e [Support for different types of custom instructions](https://docs.github.com/en/copilot/reference/custom-instructions-support).
- Visual Studio Code. [Use custom instructions](https://code.visualstudio.com/docs/agent-customization/custom-instructions).
