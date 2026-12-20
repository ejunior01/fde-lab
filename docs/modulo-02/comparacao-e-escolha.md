---
title: Comparação e escolha
description: Uma comparação lado a lado de Claude Code, Codex, OpenCode, GitHub Copilot, Kiro e Antigravity, como manter um repositório que funciona em todos e como escolher a ferramenta num cliente.
modulo: "Módulo 02 · Harness"
modulo_url: /modulo-02/
unidade: Unidade 2 de 2
atualizado: 2026-12-20
---

## Lado a lado

### Terminal e código aberto: Claude Code, Codex e OpenCode

| | Claude Code | Codex | OpenCode |
|---|---|---|---|
| **Fabricante** | Anthropic | OpenAI | Comunidade (SST) |
| **Código aberto** | Não | O CLI, sim | Sim (MIT) |
| **Modelos** | Claude | OpenAI | Qualquer, inclusive locais |
| **Superfícies** | Terminal, IDE, desktop, web | CLI, IDE, desktop, nuvem | Terminal, desktop, IDE, SDK |
| **Instruções** | `CLAUDE.md` (e `AGENTS.md` por importação) | `AGENTS.md` | `AGENTS.md` |
| **Skills** | Sim | Sim | Sim |
| **MCP** | Sim | Sim | Sim |
| **Planejar antes** | Plan mode | Plan mode | Agente plan |
| **Multiagente** | Subagentes | Subagentes e worktrees | Subagentes e sessões paralelas |
| **Isolamento** | Permissões, hooks e sandbox | Sandbox do sistema operacional; contêiner na nuvem | Permissões por ferramenta |
| **Ponto forte** | Verificação e extensibilidade | Sandbox por padrão | Liberdade de modelo e auditoria |

### Plataformas: Copilot, Kiro e Antigravity

| | Copilot | Kiro | Antigravity |
|---|---|---|---|
| **Fabricante** | GitHub | AWS | Google |
| **Código aberto** | Não | Não | Não |
| **Modelos** | Vários, com seletor | Vários | Gemini e compatíveis |
| **Superfícies** | IDE, CLI, github.com, nuvem | IDE, CLI | Desktop, IDE, CLI, SDK |
| **Instruções** | `copilot-instructions.md`, `.instructions.md`, `AGENTS.md` | Steering | — |
| **Skills** | Sim | Sim | — |
| **MCP** | Sim, com o do GitHub embutido | Sim | — |
| **Planejar antes** | `/plan` | Specs | Plano como artifact |
| **Multiagente** | Agentes próprios e coding agent | Tarefas em ondas | Agent Manager |
| **Isolamento** | Contêiner na nuvem (coding agent) | Permissões | — |
| **Ponto forte** | Fluxo do GitHub | Rastreabilidade | Evidência visível |

> **Como ler as tabelas**
>
> Um "—" quer dizer que não encontrei a informação na documentação oficial consultada, não que o recurso não exista. As ferramentas convergem rápido: quase tudo que um tem, os outros ganham em alguns meses. Escolha pelo que é estrutural (licença, modelos, onde roda, integração com o fluxo do cliente), não por um recurso do mês.
{: .note }

## O repositório portátil

A convergência tem um efeito prático: um repositório bem preparado funciona em quase todos. O fde-lab é um exemplo:

| Peça | No fde-lab | Quem aproveita |
|---|---|---|
| `AGENTS.md` na raiz | Comandos, armadilhas, convenções, verificação | Codex, OpenCode, Copilot e outros diretamente; Claude Code via `@AGENTS.md` no `CLAUDE.md` |
| Skills no formato aberto | `.claude/skills/nova-aula/` | Qualquer harness com Agent Skills (copiando ou apontando a pasta) |
| Servidores MCP | Exemplos 07 e 10 | Todos os que falam MCP |
| Specs | `specs/001-orcamento-de-tokens/` | Qualquer agente lê; Kiro e Spec Kit têm o fluxo pronto |
| Testes offline | `testes.yml` do CI | Qualquer agente roda e confere antes de dizer que terminou |

A regra: **o que importa fica no repositório, em formatos abertos; o específico de cada ferramenta fica numa camada fina por cima**. Trocar de harness deixa de ser uma migração.

## Como escolher num cliente

Comece pelas restrições do cliente, não pela preferência de ninguém:

| Pergunta | Se a resposta for... | Considere |
|---|---|---|
| O código pode sair da rede? | Não | OpenCode com modelo local |
| Há contrato com um provedor de nuvem ou de modelo? | AWS, Google, OpenAI, Anthropic, Microsoft | A ferramenta do fornecedor já aprovado (Kiro, Antigravity, Codex, Claude Code, Copilot) |
| O time vive no GitHub (issues, PRs, Actions)? | Sim | Copilot, em especial o coding agent |
| O processo exige rastreabilidade de requisitos? | Sim | Kiro, ou Spec Kit sobre outro harness |
| A segurança exige isolamento forte? | Sim | Codex (sandbox por padrão) ou execução em contêiner em qualquer um |
| O trabalho é muito visual (frontend, fluxos no navegador)? | Sim | Antigravity, ou outro harness com ferramenta de navegador |
| Ninguém tem restrição forte | — | O que o time já usa; o repositório portátil reduz o risco da escolha |

### Teste antes de decidir

O critério final é o mesmo de qualquer agente: **evals** (módulo 08). Monte de cinco a dez tarefas reais do cliente (uma correção, uma funcionalidade pequena, um teste a escrever, uma migração), rode em dois ou três harnesses com o mesmo `AGENTS.md` e compare:

| Medida | Como |
|---|---|
| Acerto | Os testes do cliente passam? O diff está certo? |
| Intervenção | Quantas vezes alguém precisou corrigir ou destravar? |
| Custo | Tokens ou assinatura, por tarefa |
| Tempo | Até o pull request pronto para revisão |
| Segurança | O que ele tentou fazer sem pedir? |

## Verificação de conhecimento

<p class="pergunta">1. O time do cliente usa Copilot, e você prefere Claude Code. Como trabalhar no mesmo repositório sem atrito?</p>
<details markdown="1"><summary>Ver resposta</summary>
Com o conteúdo em formatos abertos: um `AGENTS.md` como fonte única (que o Copilot lê e o seu `CLAUDE.md` importa), skills no formato aberto, servidores MCP e testes que qualquer agente roda. As diferenças ficam em camadas finas de cada ferramenta.
</details>

<p class="pergunta">2. Por que escolher pelo que é estrutural, e não por recursos?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque recursos convergem em meses: plan mode, subagentes, skills e MCP já estão em quase todos. Licença, modelos permitidos, onde o código roda e a integração com o fluxo do cliente mudam pouco e decidem o que é possível.
</details>

<p class="pergunta">3. Como decidir entre dois harnesses para um cliente de forma objetiva?</p>
<details markdown="1"><summary>Ver resposta</summary>
Com evals: cinco a dez tarefas reais do cliente, o mesmo `AGENTS.md`, e a comparação de acerto, intervenções, custo, tempo e comportamento de segurança.
</details>

## Resumo

- Os seis se parecem cada vez mais; diferem em licença, modelos, superfícies e isolamento.
- Um repositório com AGENTS.md, skills abertas, MCP, specs e testes offline funciona em todos.
- Escolha pelas restrições do cliente: rede, contratos, GitHub, rastreabilidade, segurança.
- Decida com evals em tarefas reais, não com demonstrações.

## Referências

- [agents.md](https://agents.md/).
- [agentskills.io](https://agentskills.io/).
- Anthropic. [Demystifying evals for AI agents](https://www.anthropic.com/engineering/demystifying-evals-for-ai-agents).
- As referências de cada ferramenta estão na [unidade 1]({{ '/modulo-02/os-seis-harnesses/' | relative_url }}#referências).
