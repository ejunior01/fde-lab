---
title: Modelos, learning loop e memória
description: Configuração de modelos e provedores no Hermes Agent, o ciclo de aprendizado em que o agente cria e melhora as próprias skills, o curador e a memória persistente em camadas, com os riscos de um agente que escreve as próprias instruções.
modulo: "Módulo 12 · Hermes"
modulo_url: /modulo-12/
unidade: Unidade 1 de 2
atualizado: 2026-12-20
---

## Configuração, modelos e provedores

O Hermes é independente de provedor: funciona com o Nous Portal, OpenRouter, OpenAI, Anthropic, Google ou qualquer endpoint compatível com a API da OpenAI, inclusive modelos locais (módulo 01). A configuração fica em `~/.hermes/config.yaml`, e as chaves em `~/.hermes/.env`.

| Recurso | Para quê |
|---|---|
| Vários "slots" de modelo | Modelos diferentes para papéis diferentes; os subagentes podem usar outro modelo ou outra rota |
| Roteamento de provedor | No OpenRouter, preferir custo, velocidade ou qualidade |
| Provedores de fallback | Trocar de provedor automaticamente quando um falha |
| Pools de credenciais | Rodar várias chaves por provedor |
| Perfis | Instalações separadas (`hermes profile create`), cada uma com memória, skills e configuração próprias |

O fallback é a versão de produção das retentativas do [módulo 08]({{ '/modulo-08/agent-loop-provedores-e-streaming/' | relative_url }}): em vez de só repetir no mesmo provedor, troca de provedor. O preço é o comportamento variar entre modelos, então os evals precisam rodar com cada um deles.

## Contexto do projeto

Como os outros harnesses, o Hermes lê arquivos de contexto do projeto (`AGENTS.md`, `CLAUDE.md`, um `.hermes.md` próprio e outros) e uma persona global em `~/.hermes/SOUL.md`. É o mesmo mecanismo do [módulo 04]({{ '/modulo-04/arquivos-de-instrucao/' | relative_url }}). O Hermes também verifica esses arquivos em busca de padrões de injeção de prompt antes de usá-los, porque um repositório clonado pode trazer instruções maliciosas.

## O learning loop

A ideia central: **skills são memória procedural**. Fatos ("o servidor de staging é X") vão para a memória; procedimentos ("como fazer deploy no Kubernetes deste cliente") vão para skills.

```
tarefa difícil resolvida
   └─> o agente escreve uma skill (SKILL.md) com o procedimento    skill_manage: create
         └─> na próxima tarefa parecida, a skill é carregada         progressive disclosure
               └─> se algo mudou ou falhou, o agente corrige a skill  skill_manage: patch
                     └─> o curador acompanha uso e envelhecimento    curator
```

| Peça | O que faz |
|---|---|
| **Formato** | O mesmo padrão aberto do [módulo 05]({{ '/modulo-05/anatomia-de-uma-skill/' | relative_url }}): pasta com `SKILL.md`, referências, modelos, scripts e assets, carregada sob demanda |
| **Onde ficam** | `~/.hermes/skills/` é a fonte de verdade; skills embutidas, instaladas do Skills Hub e criadas pelo agente vão para lá. Toda skill instalada vira um comando de barra |
| **`skill_manage`** | A ferramenta com que o agente cria, corrige (`patch`, o caminho preferido para ajustes pontuais), edita e apaga skills |
| **`/learn`** | Um comando que transforma material existente (uma página de documentação, um SDK local, uma conversa, notas) numa skill |
| **Curador** | Manutenção em segundo plano das skills criadas pelo agente: uso, envelhecimento, arquivamento e revisão por LLM |
| **Aprovação de escrita** | Uma trava opcional: com ela ligada, o que o agente grava passa por você |

### Por que isso funciona, e onde quebra

Funciona porque resolve o problema de todo agente: começar cada sessão do zero. Uma skill escrita depois de resolver o problema carrega exatamente o que faltou da primeira vez, que é o que o [módulo 05]({{ '/modulo-05/criando-testando-e-distribuindo-skills/' | relative_url }}) recomenda fazer à mão ("comece pela avaliação").

Quebra de três jeitos:

| Risco | Exemplo | Mitigação |
|---|---|---|
| **Aprendizado errado** | O agente "aprende" um atalho que funcionou por acaso e o repete | Aprovação de escrita; revisar as skills criadas; evals |
| **Envenenamento** | Uma página maliciosa leva o agente a gravar uma skill com instruções do atacante, que vale em todas as sessões futuras | Aprovação de escrita, a mesma lógica dos rascunhos do [segundo cérebro]({{ '/modulo-10/memoria-compartilhada-e-ciclo-de-vida/' | relative_url }}) |
| **Acúmulo** | Centenas de skills quase iguais, descrições que competem pela ativação | O curador: uso, envelhecimento, arquivamento |

> **O agente pode alterar qualquer skill**
>
> A documentação avisa que o agente pode modificar ou apagar qualquer skill da pasta, e que diretórios externos não são proteção se o processo puder escrever neles. Skills compartilhadas pelo time que precisam ficar intactas devem ser protegidas por permissão de arquivo, ou ficar num repositório que o agente só lê.
{: .warning }

## Memória persistente

O Hermes separa a memória em camadas, com custos diferentes:

| Camada | O que guarda | Tamanho | Quando entra no contexto |
|---|---|---|---|
| `MEMORY.md` | Notas do agente: ambiente, convenções, lições | Até 2.200 caracteres (cerca de 800 tokens) | Sempre, no início da sessão |
| `USER.md` | Perfil do usuário: preferências, estilo, expectativas | Até 1.375 caracteres (cerca de 500 tokens) | Sempre, no início da sessão |
| Busca de sessões | Todas as conversas passadas, em SQLite com busca full-text FTS5 (`~/.hermes/state.db`) | Ilimitado | Só quando o agente chama `session_search` |
| Provedores externos | Plugins como Honcho e Mem0 | Varia | Conforme o provedor |

Três decisões de projeto que valem para qualquer agente:

1. **A memória sempre presente é pequena de propósito.** Os dois arquivos somam menos de 1.300 tokens. Quando um registro novo estouraria o limite, a gravação falha e o agente precisa consolidar o que já tem, exatamente o problema de orçamento de contexto do [módulo 03]({{ '/modulo-03/orcamento-de-tokens-e-handoffs/' | relative_url }}).
2. **A memória entra como uma foto congelada no início da sessão.** O que o agente grava durante a sessão vale a partir da próxima. Isso mantém o início do prompt estável, e portanto o cache de prompt funcionando.
3. **A memória é verificada antes de ser aceita.** Registros com padrões de injeção de prompt, de exfiltração de credenciais ou com caracteres invisíveis são bloqueados, porque vão parar no prompt de sistema. É a mesma checagem do exemplo 10, com o mesmo limite: um filtro de padrões é a camada mais fraca.

| Use | Para |
|---|---|
| `USER.md` | Quem é o usuário e como ele prefere as coisas |
| `MEMORY.md` | Fatos do ambiente e lições curtas |
| Skills | Procedimentos com passos |
| Busca de sessões | "Já falamos disso na semana passada?" |

## Verificação de conhecimento

<p class="pergunta">1. O agente descobriu como fazer o deploy de um cliente depois de uma hora de tentativas. Isso vai para a memória ou para uma skill?</p>
<details markdown="1"><summary>Ver resposta</summary>
Para uma skill: é um procedimento com passos, que deve ser carregado só quando a tarefa for parecida. A memória sempre presente é pequena e fica para fatos curtos (por exemplo, "o cliente X faz deploy às sextas").
</details>

<p class="pergunta">2. Por que a memória entra como uma foto congelada no início da sessão, e não atualizada a cada gravação?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque um prompt de sistema que muda no meio da sessão invalida o cache de prompt a cada mudança e torna o comportamento menos previsível. Com a foto congelada, o início do prompt fica estável na sessão inteira, e as novidades valem a partir da próxima.
</details>

<p class="pergunta">3. Qual o risco de deixar a aprovação de escrita desligada num Hermes que navega na web?</p>
<details markdown="1"><summary>Ver resposta</summary>
Uma página maliciosa pode levar o agente a gravar uma skill ou uma memória com instruções do atacante. Diferente de uma injeção comum, ela persiste e vale em todas as sessões futuras (o envenenamento de memória do OWASP ASI06). Com a aprovação, uma pessoa vê o que será gravado.
</details>

## Resumo

- Independente de provedor, com slots de modelo, fallback e perfis isolados.
- Learning loop: o agente cria e corrige skills com `skill_manage`, e o curador cuida do acúmulo.
- Skills criadas pelo agente precisam de aprovação e revisão, como qualquer instrução vinda de fora.
- Memória em camadas: dois arquivos pequenos sempre presentes, busca de sessões sob demanda, provedores externos.
- Memória como foto congelada (cache estável) e verificada antes de ser aceita.

## Referências

- Nous Research. [Hermes Agent: documentação](https://hermes-agent.nousresearch.com/docs/) e [llms.txt](https://hermes-agent.nousresearch.com/docs/llms.txt).
- Nous Research. [Skills System](https://hermes-agent.nousresearch.com/docs/user-guide/features/skills) e [Persistent Memory](https://hermes-agent.nousresearch.com/docs/user-guide/features/memory).
- [Repositório NousResearch/hermes-agent](https://github.com/NousResearch/hermes-agent).
- MarkTechPost. [Nous Research adds /learn to Hermes Agent's skills system](https://www.marktechpost.com/2026/06/24/nous-research-adds-learn-to-hermes-agents-skills-system-capturing-workflows-as-slash-commands-without-hand-writing-skill-md/), jun. 2026.
