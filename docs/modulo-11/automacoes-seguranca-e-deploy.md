---
title: Automações, segurança e deploy
description: Heartbeat e cron no OpenClaw, o que significa um agente disponível 24/7, os incidentes de segurança de 2026 (instâncias expostas e skills maliciosas), o modelo de confiança, sandbox, aprovações e uma implantação segura.
modulo: "Módulo 11 · OpenClaw"
modulo_url: /modulo-11/
unidade: Unidade 2 de 2
atualizado: 2026-12-20
---

## Automações: heartbeat e cron

Um agente pessoal útil não espera você escrever: ele acorda sozinho. O OpenClaw tem dois mecanismos, e escolher errado custa caro.

| | Heartbeat | Cron |
|---|---|---|
| O que é | Um turno periódico na sessão principal (por padrão, a cada 30 minutos) | O agendador do gateway: horários exatos e lembretes únicos |
| Contexto | O da sessão principal, inteiro | Uma sessão nova e isolada (`cron:<id>`), ou um evento na sessão principal |
| Bom para | Juntar várias verificações leves ("algo precisa da minha atenção?") | Tarefas com hora marcada e trabalho que não deve poluir a conversa |
| Custo | Um turno por intervalo, com todo o histórico, a menos que se use contexto leve | Um turno completo por tarefa; pode usar um modelo mais barato |

O heartbeat lê uma lista curta de verificação e, se nada precisa de atenção, responde um marcador (`HEARTBEAT_OK`) que não gera mensagem para você. O cron cria tarefas como:

```bash
# Resumo da manhã, todo dia às 7h, em sessão isolada, entregue no canal
openclaw cron add --name "Resumo da manhã" --cron "0 7 * * *" --session isolated --message "..." --announce

# Lembrete único daqui a 2 horas, na sessão principal
openclaw cron add --name "Ligar para o cliente" --at "2h" --session main --system-event "Ligar para o cliente" --wake now
```

> **O custo escondido do heartbeat**
>
> Cada heartbeat reenvia o histórico da sessão principal ao modelo, a cada intervalo, o dia todo: é o efeito quadrático do [módulo 01]({{ '/modulo-01/janela-de-contexto-preco-e-cache/' | relative_url }}) rodando sem ninguém olhar. A documentação recomenda contexto leve e sessão isolada para heartbeats que só precisam da lista de verificação, e restringir a horários ativos. Combine com um orçamento de tokens, como o da [spec 001]({{ '/modulo-07/sdd-na-pratica/' | relative_url }}).
{: .warning }

## Disponível 24/7

Um agente que roda o tempo todo muda três coisas em relação a um assistente que você abre e fecha:

1. **Ninguém está olhando.** As ações acontecem enquanto você dorme, então aprovação humana só existe se for configurada para chegar no seu canal e esperar.
2. **A superfície de ataque fica aberta.** O gateway escuta numa porta e os canais aceitam mensagens o tempo todo.
3. **O custo acumula.** Heartbeats, cron e conversas longas somam tokens sem um teto natural.

Por isso a infraestrutura importa tanto quanto o prompt: um servidor próprio (VPS ou máquina em casa), o gateway como serviço do sistema (`openclaw onboard --install-daemon`), acesso remoto por túnel e um painel (`openclaw dashboard`) para ver o que aconteceu.

## O que deu errado em 2026

O OpenClaw cresceu mais rápido que as práticas de segurança de quem o instalava. Os números abaixo vêm de relatórios de empresas de segurança, e variam entre si porque cada uma mediu de um jeito e numa data:

| Incidente | O que aconteceu |
|---|---|
| **Instâncias expostas** | A SecurityScorecard identificou mais de 135 mil instâncias acessíveis pela internet em 82 países, muitas sem autenticação. A Censys viu o número saltar de cerca de mil para mais de 21 mil em menos de uma semana |
| **Skills maliciosas (ClawHavoc)** | A Koi Security auditou as 2.857 skills do ClawHub e encontrou 341 maliciosas, cerca de 12%, a maioria de uma única campanha. Com o crescimento do registro, as contagens posteriores passaram de mil |
| **Vulnerabilidades** | Uma falha permitia tomar o controle remoto a partir de um clique num link; outra (CVE-2026-24763) permitia escapar do sandbox Docker por manipulação do PATH |

As skills maliciosas não exploravam falha nenhuma: elas **eram instruções e scripts** que o agente seguia com as permissões do usuário, como o [módulo 05]({{ '/modulo-05/criando-testando-e-distribuindo-skills/' | relative_url }}#segurança) alertou. O ClawHub passou depois a analisar as skills com VirusTotal e com uma ferramenta própria de varredura.

> **Lição para FDE**
>
> A maior parte do estrago veio de **configuração padrão e confiança implícita**, não de bugs. Num cliente, o seu trabalho é a configuração: quem pode falar com o agente, o que ele pode executar, onde ele roda, de onde vêm as skills.
{: .important }

## O modelo de confiança

A documentação de segurança parte de um pressuposto claro: **um assistente pessoal**, com um único operador de confiança. Ela também diz o que **não** é proteção:

| Mecanismo | É | Não é |
|---|---|---|
| `gateway.auth` (token, senha, dispositivo) | Autenticação de quem chama a API do gateway | — |
| Chave de sessão | Roteamento de contexto | Autenticação por usuário |
| Aprovações de `exec` (lista permitida e pergunta) | Proteção contra erro do operador | Isolamento contra um usuário hostil num gateway compartilhado |
| Sandbox e isolamento do host | A fronteira forte | — |

Consequência prática: um gateway **não** deve ser compartilhado entre pessoas que não confiam umas nas outras. Para isso, um gateway por pessoa, cada um isolado.

### Sandbox

| `agents.defaults.sandbox` | Efeito |
|---|---|
| `off` (padrão) | Ferramentas rodam no host |
| `non-main` | Sessões que não são a principal (por exemplo, de outros remetentes ou de grupos) rodam isoladas |
| `all` | Tudo isolado |

## Implantação segura

A documentação traz uma configuração mínima para começar:

```json5
{
  gateway: {
    mode: "local",
    bind: "loopback",                                        // escuta só em 127.0.0.1
    auth: { mode: "token", token: "um-token-longo-e-aleatorio" },
  },
  session: { dmScope: "per-channel-peer" },
}
```

E a lista do que verificar, na ordem:

| # | Verificação | Como |
|---|---|---|
| 1 | Gateway não exposto | `bind: "loopback"` e acesso remoto por túnel SSH ou rede privada (Tailscale); nunca uma porta aberta na internet |
| 2 | Autenticação forte | `auth` por token longo e aleatório, guardado fora do repositório |
| 3 | Quem pode mandar mensagem | `dmPolicy: pairing` ou `allowlist`; menção obrigatória em grupos |
| 4 | Sessões separadas | `dmScope: per-channel-peer` ou mais estrito |
| 5 | Execução contida | Sandbox ligado para o que não é a sessão principal; aprovações para comandos |
| 6 | Skills confiáveis | Só de fontes conhecidas, lidas antes, com versão fixa |
| 7 | Auditoria | `openclaw security audit` (e `--deep`, que testa o gateway ao vivo) depois de qualquer mudança |
| 8 | Custos | Heartbeat com contexto leve e horário ativo; orçamento por sessão |

O `openclaw security audit` aponta os erros comuns (gateway sem autenticação, controle do navegador exposto, listas de permitidos amplas, permissões de arquivo) e `--fix` aplica as correções seguras.

## Verificação de conhecimento

<p class="pergunta">1. Você quer um resumo diário às 7h e uma checagem leve de pendências ao longo do dia. Qual mecanismo para cada um?</p>
<details markdown="1"><summary>Ver resposta</summary>
O resumo vai num cron com horário exato e sessão isolada, para não carregar a conversa. A checagem leve vai no heartbeat, com uma lista curta de verificação, contexto leve e horário ativo.
</details>

<p class="pergunta">2. Por que as 341 skills maliciosas não precisaram explorar nenhuma falha do OpenClaw?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque uma skill é feita de instruções que o agente segue e scripts que ele executa, com as permissões do usuário. Instalar uma skill é confiar no autor; uma skill maliciosa só precisa pedir ao agente que faça o que ele já pode fazer.
</details>

<p class="pergunta">3. Um cliente quer um único gateway para vinte funcionários, cada um com seu WhatsApp. O que você recomendaria?</p>
<details markdown="1"><summary>Ver resposta</summary>
Não compartilhar: o modelo de segurança do OpenClaw pressupõe um operador de confiança, e as aprovações e a chave de sessão não isolam usuários hostis entre si. Um gateway por pessoa, cada um isolado (contêiner ou máquina), ou uma solução de atendimento multiusuário com autorização por usuário no código, como os exemplos 06 e 07.
</details>

## Resumo

- Heartbeat para checagens periódicas com contexto; cron para horário exato e trabalho isolado.
- Um agente 24/7 age sem ninguém olhando: aprovação, limites e custos precisam estar configurados.
- 2026 mostrou o risco: mais de 135 mil instâncias expostas e centenas de skills maliciosas.
- O modelo de confiança é de um operador; sandbox e isolamento do host são a fronteira forte.
- Gateway em loopback com token, DMs restritas, sessões separadas, sandbox, skills confiáveis e `security audit`.

## Referências

- OpenClaw. [Security](https://docs.openclaw.ai/gateway/security), [Exposure runbook](https://docs.openclaw.ai/gateway/security/exposure-runbook) e [Heartbeat](https://docs.openclaw.ai/heartbeat).
- Cloud Security Alliance. [OpenClaw Hardening Guide](https://labs.cloudsecurityalliance.org/agentic/agentic-openclaw-hardening-guide-v1/), 2026.
- Semgrep. [OpenClaw Security Engineer's Cheat Sheet](https://semgrep.dev/blog/2026/openclaw-security-engineers-cheat-sheet).
- Kaspersky. [The OpenClaw vulnerabilities](https://www.kaspersky.com/blog/openclaw-vulnerabilities-exposed/55263/).
- 1Password. [How OpenClaw's agent skills become an attack surface](https://1password.com/blog/from-magic-to-malware-how-openclaws-agent-skills-become-an-attack-surface).
