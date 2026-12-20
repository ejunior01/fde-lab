---
title: Os seis harnesses
description: O que um harness de agente de código faz e o perfil de Claude Code, OpenAI Codex, OpenCode, GitHub Copilot, Kiro e Google Antigravity, com o que cada um tem de característico.
modulo: "Módulo 02 · Harness"
modulo_url: /modulo-02/
unidade: Unidade 1 de 2
atualizado: 2026-12-20
---

## O que um harness faz

Todo harness implementa o loop do [módulo 08]({{ '/modulo-08/agent-loop-provedores-e-streaming/' | relative_url }}) com um conjunto de ferramentas de desenvolvimento. O que muda entre eles são as camadas em volta:

| Camada | Pergunta | Módulo |
|---|---|---|
| **Contexto do projeto** | Que arquivos de instrução ele lê? | 04 · Rules |
| **Conhecimento sob demanda** | Ele carrega skills? | 05 · Skills |
| **Extensão** | Ele conecta servidores MCP? | 06 · MCP |
| **Planejamento** | Ele separa planejar de executar? | 07 · SDD |
| **Permissões e isolamento** | O que ele pode fazer sem perguntar, e onde os comandos rodam? | 08 e 11 |
| **Paralelismo** | Ele roda subagentes ou vários agentes? | 08 |
| **Superfície** | Terminal, IDE, app, nuvem? | — |

> **Uma ressalva sobre datas**
>
> Estas ferramentas mudam toda semana. O que está aqui foi conferido na documentação oficial e em anúncios até dezembro de 2026. Antes de recomendar uma delas a um cliente, confira a versão atual.
{: .warning }

## Claude Code

O agente de código da Anthropic, no terminal, na IDE, no app desktop e na web.

| Característica | Como |
|---|---|
| Instruções | `CLAUDE.md` em vários escopos, com importações e regras por caminho em `.claude/rules/` ([módulo 04]({{ '/modulo-04/arquivos-de-instrucao/' | relative_url }})) |
| Skills | Agent Skills em `.claude/skills/` e plugins |
| Planejamento | Plan mode, que separa explorar de executar |
| Permissões | Modos de permissão (incluindo o modo automático, que dispensa perguntas a cada comando) e regras por ferramenta |
| Garantias | Hooks (`PreToolUse` e outros), código que roda antes ou depois das ferramentas e pode bloquear ações |
| Paralelismo | Subagentes, inclusive revisores com ferramentas só de leitura |
| Verificação | Comandos para dar ao agente uma condição de pronto (`/goal`) e para verificar o app rodando |

O característico: as **boas práticas da documentação** são quase um curso de agentes. Dar ao agente uma checagem para rodar, pedir evidência, usar a spec como contrato com o revisor (módulo 07).

## OpenAI Codex

O agente de código da OpenAI, em várias superfícies: CLI (de código aberto), extensão de IDE, app desktop e nuvem.

| Característica | Como |
|---|---|
| Instruções | `AGENTS.md`, combinados de cima para baixo: global em `~/.codex`, raiz do repositório, pasta atual |
| Configuração | `config.toml` |
| Permissões | Duas chaves independentes: **modo de sandbox** (por exemplo, escrita só no workspace, o padrão local) e **política de aprovação** (quando perguntar antes de sair do sandbox, usar a rede ou rodar algo fora do conjunto confiável) |
| Isolamento | No computador, mecanismos do sistema operacional aplicam o sandbox; na nuvem, contêineres gerenciados pela OpenAI, com segredos removidos antes da fase do agente e rede desligada por padrão |
| Extensão | MCP e skills |
| Paralelismo | Subagentes e worktrees do Git |

O característico: o **sandbox no nível do sistema operacional** por padrão, que é exatamente a lição dos módulos 11 e 12 (a contenção de verdade fica fora do processo do agente). E o `AGENTS.md` nasceu aqui.

## OpenCode

Agente de código **aberto (MIT)** e independente de provedor, feito pela equipe por trás do SST. Roda no terminal, num app desktop e como extensão de IDE.

| Característica | Como |
|---|---|
| Modelos | Mais de 75 provedores, inclusive modelos locais |
| Agentes embutidos | **build** (padrão, acesso completo), **plan** (só leitura: nega edições e pergunta antes de comandos), e um subagente geral para buscas e tarefas de várias etapas |
| Ferramentas | Leitura e edição de arquivos, comandos, diagnósticos do LSP |
| Extensão | MCP, plugins, agentes próprios, permissões configuráveis por ferramenta |
| Outros | Várias sessões em paralelo, desfazer e refazer, SDK |

O característico: **código aberto e qualquer modelo**. Para um cliente que exige modelo local ou um provedor específico, ou que quer auditar o harness, é a escolha natural. A troca de Tab entre build e plan é a forma mais simples de "planejar antes de executar".

## GitHub Copilot

Não é uma ferramenta, é uma família, com o GitHub no centro:

| Superfície | O que é |
|---|---|
| Copilot no VS Code e em outras IDEs | Completação, chat e modo agente |
| **Copilot CLI** | Agente no terminal, disponível em todos os planos do Copilot, com o servidor MCP do GitHub embutido, plugins e um modo autopiloto para tarefas confiáveis |
| **Copilot coding agent** | Agente assíncrono na nuvem: você atribui uma issue, ele abre um pull request; com escolha de modelo, autorrevisão e varredura de segurança |

| Característica | Como |
|---|---|
| Instruções | `.github/copilot-instructions.md`, `.github/instructions/*.instructions.md` com `applyTo`, e `AGENTS.md` ([módulo 04]({{ '/modulo-04/arquivos-de-instrucao/' | relative_url }})) |
| Agentes próprios | Arquivos Markdown em `.github/agents/`, no repositório, no usuário (`~/.copilot/agents`), na organização ou na empresa |
| Skills | Carregadas quando relevantes, no coding agent, no CLI e no VS Code |

O característico: **o fluxo do GitHub**. Issue vira pull request, revisão é revisão de PR, e agentes e instruções podem ser definidos para a organização inteira. Num cliente que já vive no GitHub, a adoção é a menor.

## Kiro

A IDE e o CLI de agente da AWS, construídos em torno de **specs** (o [módulo 07]({{ '/modulo-07/fundamentos-de-sdd/' | relative_url }}) cobre o fluxo em detalhe).

| Característica | Como |
|---|---|
| Specs | `requirements.md` (histórias e critérios em EARS), `design.md` e `tasks.md` em `.kiro/specs/<nome>/`; fluxos começando pelos requisitos ou pelo design, specs de bug e Quick Spec |
| Execução | Tarefas num grafo de dependências, executadas em ondas |
| Verificação | Testes baseados em propriedades derivados dos requisitos (na IDE) |
| Instruções | *Steering*: arquivos de orientação do projeto |
| Automação | Hooks disparados por eventos |
| Extensão | MCP, Agent Skills, agentes próprios, *Powers* |

O característico: **a spec é o produto**. Para um cliente que precisa de rastreabilidade (requisito, design, tarefa, teste), o Kiro dá isso pronto.

## Google Antigravity

A plataforma de desenvolvimento agêntico do Google DeepMind, lançada com o Gemini 3. Hoje é uma família: app desktop, IDE, extensões, CLI e SDK.

| Característica | Como |
|---|---|
| Duas superfícies | **Editor**: uma IDE com IA (completação, comandos e agente na lateral). **Agent Manager**: um painel para criar, orquestrar e observar vários agentes trabalhando em paralelo em vários workspaces |
| Alcance do agente | Editor, terminal **e navegador**: escreve o código, sobe o app e o testa no Chrome |
| **Artifacts** | Em vez de mostrar cada chamada de ferramenta, o agente produz entregas fáceis de conferir: lista de tarefas, plano de implementação, explicação passo a passo, capturas de tela, gravações do navegador |
| Feedback | Comentários em qualquer artifact para orientar o agente |

O característico: **verificação visível**. O problema de delegar a um agente é confiar no resultado sem ler centenas de chamadas de ferramenta, e os artifacts atacam exatamente isso. É a ideia de "peça evidência" do Claude Code, transformada em interface.

## Verificação de conhecimento

<p class="pergunta">1. Qual a diferença entre o modo de sandbox e a política de aprovação no Codex?</p>
<details markdown="1"><summary>Ver resposta</summary>
O sandbox define o que o agente consegue fazer (por exemplo, escrever só no workspace), aplicado pelo sistema operacional. A política de aprovação define quando ele pergunta antes de ir além disso (sair do sandbox, usar a rede). São independentes: dá para ter sandbox estrito sem perguntas, ou sandbox amplo com perguntas.
</details>

<p class="pergunta">2. Um cliente exige que o código não saia da rede dele e só aceita modelos rodando localmente. Qual dos seis atende com menos esforço?</p>
<details markdown="1"><summary>Ver resposta</summary>
O OpenCode: é de código aberto, independente de provedor e aceita modelos locais. Os outros estão ligados, em graus diferentes, aos modelos e às nuvens dos seus fabricantes.
</details>

<p class="pergunta">3. Que problema os artifacts do Antigravity resolvem?</p>
<details markdown="1"><summary>Ver resposta</summary>
O de confiar no trabalho delegado sem ler cada chamada de ferramenta. Planos, listas de tarefas, capturas e gravações do navegador são evidências que uma pessoa confere rápido, e que podem receber comentários.
</details>

## Resumo

- Harness é o loop, as ferramentas, as permissões, o contexto e a interface em volta do modelo.
- Claude Code: hooks, subagentes, plan mode e boas práticas de verificação.
- Codex: AGENTS.md e sandbox no nível do sistema operacional, local e na nuvem.
- OpenCode: código aberto, qualquer modelo, agentes build e plan.
- Copilot: a família integrada ao GitHub, do CLI ao agente que abre pull requests.
- Kiro: specs com EARS como centro do fluxo.
- Antigravity: Agent Manager e artifacts para conferir o trabalho delegado.

## Referências

- Anthropic. [Claude Code: best practices](https://code.claude.com/docs/en/best-practices).
- OpenAI. [Codex: agent approvals and security](https://developers.openai.com/codex/agent-approvals-security) e [sandboxing](https://developers.openai.com/codex/sandbox).
- OpenCode. [opencode.ai](https://opencode.ai/) e [repositório](https://github.com/anomalyco/opencode).
- GitHub. [Copilot CLI is now generally available](https://github.blog/changelog/2026-02-25-github-copilot-cli-is-now-generally-available/), [custom agents](https://docs.github.com/en/copilot/concepts/agents/copilot-cli/about-custom-agents) e [What's new with Copilot coding agent](https://github.blog/2026/02/whats-new-with-github-copilot-coding-agent/).
- Kiro. [Specs](https://kiro.dev/docs/specs/).
- Google. [Build with Google Antigravity](https://developers.googleblog.com/en/build-with-google-antigravity-our-new-agentic-development-platform/).
