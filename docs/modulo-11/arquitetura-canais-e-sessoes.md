---
title: Arquitetura, canais e sessões
description: Como o OpenClaw se organiza em gateway, runtime e workspace, como canais e políticas de mensagem direta funcionam, como as sessões são separadas e como memória, ferramentas e skills entram no agente.
modulo: "Módulo 11 · OpenClaw"
modulo_url: /modulo-11/
unidade: Unidade 1 de 2
atualizado: 2026-12-20
---

## De onde veio

O projeto começou no fim de 2025 como um experimento de fim de semana de Peter Steinberger, chamado Clawdbot. Depois de um pedido da Anthropic sobre o nome, virou Moltbot em 27 de janeiro de 2026 e OpenClaw três dias depois. Em fevereiro, Steinberger anunciou que ia para a OpenAI e que o projeto seguiria como código aberto numa fundação independente. O código é MIT.

A troca rápida de nomes teve um efeito de segurança que vale lembrar: domínios, repositórios e pacotes com os nomes antigos foram usados por golpistas. Instale só pelas fontes oficiais.

## As três peças

| Peça | O que é | Onde fica |
|---|---|---|
| **Gateway** | Um processo sempre ligado, servidor WebSocket, que recebe mensagens dos canais, encaminha para os agentes, gerencia sessões, executa ferramentas e devolve as respostas | Configuração em `~/.openclaw/openclaw.json` (JSON5); porta padrão 18789 |
| **Runtime do agente** | O loop do agente (módulo 08), com ferramentas, memória e roteamento entre vários agentes | Dentro do gateway |
| **Workspace** | A pasta de trabalho do agente, com os arquivos que definem quem ele é e o que lembra | `~/.openclaw/workspace/` |

A própria FAQ do projeto resume a divisão: o gateway é o plano de controle sempre ligado; o assistente é o produto.

### Os arquivos do workspace

| Arquivo | Papel | Paralelo no curso |
|---|---|---|
| `AGENTS.md` | Instruções do agente | AGENTS.md do módulo 04 |
| `SOUL.md` | Persona e limites | Prompt de sistema |
| `IDENTITY.md` | Nome e identidade do agente | — |
| `USER.md` | Perfil do usuário | Memória do usuário (módulo 03) |
| `TOOLS.md` | Notas do usuário sobre uso de ferramentas | Descrições de ferramentas |
| `MEMORY.md` | Memória de longo prazo | Segundo cérebro (módulo 10), em escala pessoal |
| `skills/` | Skills do workspace | Agent Skills (módulo 05) |

As transcrições das sessões ficam em JSONL, por agente, em `~/.openclaw/agents/<agentId>/sessions/`.

> **O workspace não é uma prisão**
>
> A documentação avisa: o workspace não é um sandbox. Caminhos absolutos alcançam o resto da máquina, a menos que o sandbox esteja ligado (unidade 2).
{: .warning }

## Canais

Um canal é uma integração com um aplicativo de mensagens. Cada um é ligado em `channels.<canal>` e controlado por uma política de mensagens diretas:

| `dmPolicy` | Quem pode falar com o agente |
|---|---|
| `pairing` (padrão) | Quem completar o pareamento, aprovado pelo dono |
| `allowlist` | Só quem estiver em `allowFrom` |
| `open` | Qualquer pessoa |
| `disabled` | Ninguém, por mensagem direta |

Em grupos, o agente responde por padrão só quando mencionado (`requireMention: true`).

```json5
{
  agents: { defaults: { workspace: "~/.openclaw/workspace", model: { primary: "anthropic/claude-sonnet-5-5" } } },
  channels: {
    whatsapp: { enabled: true, dmPolicy: "allowlist", allowFrom: ["+5511999990000"] },
  },
}
```

Um agente que executa comandos na sua máquina e aceita mensagem de qualquer número é um shell remoto aberto. `open` só faz sentido para um agente sem ferramentas perigosas.

## Sessões

Uma sessão é uma conversa com contexto próprio. O `session.dmScope` decide como as mensagens diretas se dividem:

| `dmScope` | Efeito |
|---|---|
| `main` | Uma sessão única compartilhada: tudo o que chega, de qualquer canal, cai no mesmo contexto |
| `per-channel-peer` (padrão) | Uma sessão por remetente e por canal |
| `per-account-channel-peer` | O mais estrito: separa também por conta |

A diferença é de segurança, não só de organização. Com `main`, o que uma pessoa disse aparece no contexto da conversa com outra. E a documentação de segurança é explícita: a chave de sessão serve para **roteamento**, não é autenticação por usuário.

### O paralelo com o exemplo 06

O [exemplo 06](https://github.com/ejunior01/fde-lab/tree/main/06-whatsapp-checkpoints) resolve o mesmo problema em miniatura: cada telefone tem sua pasta (`.conversas/<telefone>/`), o número é validado, e o estado sobrevive entre mensagens com checkpoints. O OpenClaw generaliza isso para vários canais, vários agentes (`agents.list` e `bindings` decidem qual agente atende qual canal ou conta) e compactação do histórico.

## Memória, ferramentas e skills

**Memória.** A memória vive em disco (`MEMORY.md` e notas no workspace); o contexto é a janela atual do modelo, que pode ser compactada. É a separação do [módulo 03]({{ '/modulo-03/memoria-e-compactacao/' | relative_url }}): o que está na janela é passageiro, o que está no disco persiste. O backend padrão é embutido, e há alternativas externas.

**Ferramentas.** Navegador, execução de comandos (`exec`), busca na web, arquivos, agendamento, subagentes. O poder do OpenClaw vem daqui, e o risco também.

**Skills.** O mesmo formato do [módulo 05]({{ '/modulo-05/anatomia-de-uma-skill/' | relative_url }}): uma pasta com `SKILL.md` (`name`, `description` e metadados próprios em `metadata.openclaw`, como binários e variáveis de ambiente exigidos). A precedência vai do mais específico ao mais geral: `<workspace>/skills`, `<workspace>/.agents/skills`, `~/.agents/skills`, `~/.openclaw/skills`, as embutidas e, por fim, pastas extras configuradas. O registro público de skills é o **ClawHub**, e foi por ele que veio o maior incidente de segurança do projeto (unidade 2).

## Verificação de conhecimento

<p class="pergunta">1. Qual a diferença entre o gateway e o workspace?</p>
<details markdown="1"><summary>Ver resposta</summary>
O gateway é o processo sempre ligado que conecta canais, sessões, agentes e ferramentas. O workspace é a pasta com os arquivos que definem o agente (instruções, persona, perfil do usuário, memória, skills).
</details>

<p class="pergunta">2. Um cliente quer o agente atendendo a família inteira pelo mesmo número de WhatsApp, com <code>dmScope: main</code>. Qual o problema?</p>
<details markdown="1"><summary>Ver resposta</summary>
Todas as conversas caem no mesmo contexto: o que uma pessoa diz pode aparecer na resposta para outra. Use `per-channel-peer` (ou o mais estrito), e lembre que a chave de sessão não autentica ninguém: quem pode falar com o agente é decidido pela política de DM e pela lista de permitidos.
</details>

<p class="pergunta">3. Por que <code>dmPolicy: open</code> é perigoso num agente com a ferramenta <code>exec</code>?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque qualquer pessoa que descubra o número pode mandar mensagens que o agente transforma em comandos na máquina. É, na prática, um acesso remoto aberto, protegido só pela capacidade do modelo de recusar.
</details>

## Resumo

- Gateway (plano de controle sempre ligado), runtime (o loop) e workspace (os arquivos do agente).
- O workspace tem AGENTS.md, SOUL.md, USER.md, MEMORY.md e skills; não é um sandbox.
- Canais com política de DM (`pairing` por padrão) e menção obrigatória em grupos.
- Sessões por remetente e canal; a chave de sessão roteia, não autentica.
- Skills no formato aberto, com o ClawHub como registro público.

## Referências

- OpenClaw. [Documentação](https://docs.openclaw.ai/) e [FAQ](https://docs.openclaw.ai/help/faq).
- OpenClaw. [Security](https://docs.openclaw.ai/gateway/security).
- The Register. [OpenAI grabs OpenClaw creator Peter Steinberger to build personal agents](https://www.theregister.com/2026/02/16/open_ai_grabs_openclaw), fev. 2026.
- Código relacionado: [exemplo 06](https://github.com/ejunior01/fde-lab/tree/main/06-whatsapp-checkpoints) e [exemplo 10](https://github.com/ejunior01/fde-lab/tree/main/10-segundo-cerebro).
