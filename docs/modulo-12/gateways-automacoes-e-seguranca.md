---
title: Gateways, automações e segurança
description: O gateway de mensagens e o Tool Gateway do Hermes Agent, automações agendadas, subagentes, integração com MCP, backends de execução em contêineres e o modelo de segurança em camadas, com aprovação de comandos e isolamento.
modulo: "Módulo 12 · Hermes"
modulo_url: /modulo-12/
unidade: Unidade 2 de 2
atualizado: 2026-12-20
---

## Os dois gateways

| | Messaging Gateway | Tool Gateway |
|---|---|---|
| Liga o agente a | Pessoas, pelos aplicativos de mensagens | Ferramentas hospedadas |
| O que oferece | Telegram, Discord, Slack, WhatsApp, Signal, e-mail, SMS e mais de uma dezena de outras plataformas, a partir de um processo | Busca na web, geração de imagens, voz (TTS) e navegador na nuvem, pela assinatura do Nous Portal, sem chaves extras |
| Risco principal | Quem pode mandar ordens ao agente | Mais um fornecedor com acesso ao que o agente faz |

O Messaging Gateway é o equivalente do gateway do OpenClaw (módulo 11), com a mesma regra de ouro: **autorização de quem fala com o agente**, por lista de usuários permitidos (por exemplo `GATEWAY_ALLOWED_USERS`) ou pareamento por mensagem direta. Sem isso, qualquer pessoa que encontre o bot fala com um agente que executa comandos.

Com o gateway, o Hermes não precisa estar no seu computador: ele pode rodar num servidor barato e ser acionado do celular.

## Automações agendadas

O Hermes tem um cron embutido, em que a tarefa é descrita em linguagem natural, pode usar skills e entrega o resultado em qualquer plataforma conectada:

```
"Toda segunda às 9h, resuma as issues abertas do repositório e mande no Telegram."
```

| Cuidado | Por quê |
|---|---|
| A tarefa roda sem ninguém olhando | Ações destrutivas precisam de aprovação que chegue ao seu canal, ou de um backend isolado |
| Cada execução custa tokens | Uma tarefa de hora em hora com contexto grande é uma conta que cresce sozinha |
| Falhas são silenciosas | A documentação tem um guia só para tarefas que não disparam ou não entregam: monitore |

## Subagentes

A ferramenta `delegate_task` cria agentes filhos isolados para trabalho paralelo: pesquisa em várias frentes, revisão de código, mudanças em vários arquivos. Cada subagente pode usar um modelo ou uma rota diferente.

Valem as regras do [módulo 08]({{ '/modulo-08/multiagente-workflows-e-intervencao-humana/' | relative_url }}): paralelismo ajuda em tarefas independentes e de valor alto, e multiplica o uso de tokens. Para vários agentes no mesmo repositório, o Hermes documenta o uso de git worktrees, para que um não sobrescreva o trabalho do outro.

## MCP

O Hermes se conecta a servidores MCP (módulo 06), com controle de quais ferramentas de cada servidor são carregadas. Filtrar importa por dois motivos: cada ferramenta ocupa contexto, e cada ferramenta é uma capacidade a mais para um agente enganado.

Os servidores MCP rodam como subprocessos, e o Hermes **filtra as variáveis de ambiente** que eles recebem: um servidor MCP não herda automaticamente as chaves do agente. É a aplicação do princípio do menor privilégio às credenciais.

O servidor do [exemplo 10](https://github.com/ejunior01/fde-lab/tree/main/10-segundo-cerebro) funcionaria aqui sem mudança: o Hermes ganharia uma base de conhecimento compartilhada com curadoria, além da memória própria.

## Onde os comandos rodam

A ferramenta de terminal tem vários backends, e a escolha é a decisão de segurança mais importante:

| Backend | Isolamento | Aprovação de comandos perigosos |
|---|---|---|
| `local` | Nenhum: roda no seu computador | Sim |
| `ssh` | Outra máquina | Sim |
| `docker`, `singularity` | Contêiner | Não: o contêiner é a fronteira |
| `modal`, `daytona` | Ambiente na nuvem, que hiberna quando ocioso | Não |

A lógica do Hermes é explícita: dentro de um contêiner, um comando destrutivo não alcança o host, então as perguntas de aprovação são dispensadas.

### Aprovação de comandos

No backend local, cada comando é comparado com uma lista de padrões perigosos. Quando casa, o agente para e pergunta:

| Resposta | Efeito |
|---|---|
| Uma vez | Libera só este comando |
| Sessão | Libera o padrão até o fim da sessão |
| Sempre | Grava o padrão em `command_allowlist` no `config.yaml` |
| Negar | Bloqueia; o agente é avisado e não deve tentar de novo |

No gateway de mensagens, a pergunta chega no chat e espera um "sim". Existe também um **modo YOLO** (`hermes --yolo`) que dispensa todas as aprovações da sessão, com um aviso vermelho permanente na tela.

> **"Sempre" é para sempre**
>
> Cada padrão aprovado com "sempre" vale silenciosamente em todas as sessões futuras. Revise a `command_allowlist` de tempos em tempos, como você revisaria as permissões de um usuário.
{: .warning }

## O modelo de segurança

A documentação descreve uma defesa em camadas:

| Camada | O que protege |
|---|---|
| Autorização de usuários | Quem pode falar com o agente (listas, pareamento) |
| Aprovação de comandos perigosos | Ações destrutivas, com uma pessoa no meio |
| Isolamento em contêiner | O host, contra o que o agente executa |
| Filtragem de credenciais do MCP | As chaves do agente, contra servidores MCP |
| Varredura de arquivos de contexto | Instruções maliciosas em arquivos do projeto |
| Isolamento de sessões e validação de entradas | Vazamento entre conversas e injeção de comandos |

E a política de segurança do repositório diz a frase que resume o módulo inteiro: **nada dentro do processo do agente é contenção**, nem a trava de aprovação, nem a redação de saída, nem um filtro de padrões, nem uma lista de ferramentas permitidas. A única fronteira de segurança é o isolamento no nível do sistema operacional.

### Para rodar num computador de trabalho

| Prática | Como |
|---|---|
| Tirar a execução do host | Backend `docker` ou remoto |
| Não levar segredos para o contêiner | `docker_forward_env: []` (lista explícita, vazia por padrão) |
| Manter as chaves fora do sandbox | O proxy de saída que injeta credenciais, sem expô-las ao ambiente remoto |
| Limitar a rede | Isolamento de saída do contêiner para uma lista de hosts permitidos |
| Restringir quem fala com o agente | `GATEWAY_ALLOWED_USERS` |
| Poder desfazer | Checkpoints e rollback dos arquivos alterados |

## Hermes, OpenClaw e o laboratório

| | OpenClaw | Hermes | No laboratório |
|---|---|---|---|
| Foco | Assistente pessoal multicanal | Agente que aprende com o uso | Agentes de atendimento com regras de negócio |
| Memória | `MEMORY.md` e notas no workspace | `MEMORY.md`, `USER.md` e busca de sessões | Checkpoints (06), segundo cérebro (10) |
| Skills | ClawHub, escritas por terceiros | Criadas e melhoradas pelo próprio agente | Escritas e testadas à mão (05) |
| Automação | Heartbeat e cron | Cron em linguagem natural | — |
| Fronteira de segurança | Sandbox e isolamento do host | Backend em contêiner | Autorização no código, aprovação, limites |

A lição comum aos dois: quanto mais autonomia e persistência um agente tem, mais a segurança sai do prompt e vai para a **infraestrutura** (onde ele roda, quem fala com ele, que credenciais ele vê) e para a **curadoria** (o que ele grava e passa a seguir).

## Verificação de conhecimento

<p class="pergunta">1. Por que o Hermes não pede aprovação de comandos perigosos no backend Docker?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque o contêiner é a fronteira: um comando destrutivo lá dentro não alcança o host. A aprovação é uma proteção dentro do processo do agente, e a própria política de segurança diz que só o isolamento do sistema operacional é contenção.
</details>

<p class="pergunta">2. Um servidor MCP de terceiros vai rodar como subprocesso do Hermes. Que proteção existe para as chaves do agente?</p>
<details markdown="1"><summary>Ver resposta</summary>
A filtragem de variáveis de ambiente: o subprocesso não herda automaticamente as credenciais do agente. Mesmo assim, o servidor recebe o que o agente lhe passa nas chamadas, então vale escolher servidores confiáveis e carregar só as ferramentas necessárias.
</details>

<p class="pergunta">3. Você aprovou <code>rm</code> com "sempre" numa sessão de limpeza. Qual o efeito nas sessões seguintes?</p>
<details markdown="1"><summary>Ver resposta</summary>
O padrão foi gravado na `command_allowlist` e passa a ser aprovado em silêncio em todas as sessões futuras, inclusive em tarefas agendadas sem ninguém olhando. Remova-o com `hermes config edit` depois da limpeza, ou prefira "sessão".
</details>

## Resumo

- Messaging Gateway leva o agente às plataformas de mensagem; o Tool Gateway traz ferramentas hospedadas.
- Cron em linguagem natural e subagentes isolados, com os custos de qualquer automação e de qualquer multiagente.
- MCP com filtro de ferramentas e de credenciais.
- O backend de execução é a decisão de segurança principal: contêiner é fronteira, aprovação não é.
- Defesa em camadas, mas só o isolamento do sistema operacional contém o agente.

## Referências

- Nous Research. [Security](https://hermes-agent.nousresearch.com/docs/user-guide/security/) e [Running Hermes on a work machine](https://hermes-agent.nousresearch.com/docs/guides/secure-hermes-on-a-work-machine).
- Nous Research. [Documentação](https://hermes-agent.nousresearch.com/docs/) e [llms.txt](https://hermes-agent.nousresearch.com/docs/llms.txt), com as páginas de Messaging Gateway, Tool Gateway, Cron, Delegation e MCP.
- Nous Research. [SECURITY.md](https://github.com/NousResearch/hermes-agent/security).
