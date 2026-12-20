---
title: "Fundamentos: specs, EARS e ferramentas"
description: O que é spec-driven development, os níveis spec-first, spec-anchored e spec-as-source, os artefatos de requisitos, design e tarefas, a notação EARS e as ferramentas Spec Kit, Kiro e Claude Code.
modulo: "Módulo 07 · Spec-Driven Development"
modulo_url: /modulo-07/
unidade: Unidade 1 de 2
atualizado: 2026-12-20
---

## O problema

Pedir "adicione limite de gasto ao agente" a um agente de código produz *alguma* implementação. Ela pode limitar por dia em vez de por conversa, contar só tokens de saída, derrubar a conversa em vez de passar para um humano, ou não ter teste nenhum. Cada uma dessas decisões foi tomada pelo modelo, em silêncio.

As boas práticas do Claude Code resumem o risco: deixar o agente pular direto para o código pode produzir código que resolve o problema errado. E, sem algo que diga se o trabalho está pronto, o agente para quando o trabalho **parece** pronto.

SDD resolve as duas pontas: a spec decide o que construir **antes**, e os critérios de aceite dizem quando está pronto **depois**.

## Definição e níveis

A definição ainda está em evolução. Na leitura de Birgitta Böckeler (Thoughtworks), SDD significa escrever uma spec antes de escrever código com IA, e essa spec vira a fonte de verdade para a pessoa e para o agente. O Technology Radar da Thoughtworks classificou a técnica como "Assess" em novembro de 2025.

Böckeler distingue três níveis:

| Nível | O que acontece com a spec | Na prática |
|---|---|---|
| **Spec-first** | Escrita antes, usada na tarefa, depois pode ser descartada | O mais comum. Um `SPEC.md` para uma funcionalidade |
| **Spec-anchored** | Mantida depois da entrega e atualizada quando a funcionalidade muda | Specs versionadas no repositório, como `specs/001-...` |
| **Spec-as-source** | A spec é o artefato principal; o código é gerado a partir dela e não é editado à mão | Aspiração. Nenhuma ferramenta atual entrega isso de forma madura |

> **SDD não é waterfall**
>
> A spec é curta, feita para uma funcionalidade, revisada em minutos e alterada quando a implementação ensina algo. O ciclo é de horas, não de meses. O que muda é a ordem: decidir, depois construir, depois provar.
{: .note }

## Os três artefatos

Kiro e Spec Kit convergiram para a mesma sequência, em que cada artefato alimenta o próximo:

| Artefato | Responde | Contém | Quem revisa |
|---|---|---|---|
| **Requisitos** | *O quê* e *por quê* | Contexto, histórias, requisitos numerados, critérios de aceite, fora do escopo | Cliente, produto, FDE |
| **Design** | *Como* | Componentes alterados, fluxo, decisões e alternativas descartadas, riscos | Engenharia |
| **Tarefas** | *Em que ordem* | Passos pequenos, cada um ligado aos requisitos que atende | Quem implementa (pessoa ou agente) |

A **rastreabilidade** é o que dá valor ao conjunto: cada tarefa cita requisitos, cada critério de aceite verifica requisitos, cada teste implementa um critério. Um requisito sem teste é uma promessa; um teste sem requisito é código sem dono.

### O que fica de fora

Uma seção "Fora do escopo" é tão importante quanto os requisitos. Ela impede o agente (e o cliente) de expandir o trabalho, e registra o que foi conscientemente adiado.

## EARS: requisitos que dá para testar

**EARS** (*Easy Approach to Requirements Syntax*) foi criado por Alistair Mavin e colegas da Rolls-Royce, apresentado na conferência RE'09 do IEEE em 2009, para requisitos de sistemas de motores aeronáuticos. A ideia é restringir de leve a linguagem natural com poucas palavras-chave, mantendo a legibilidade e eliminando ambiguidade.

A regra de base: um requisito tem zero ou mais pré-condições, zero ou um gatilho, exatamente um sistema e uma ou mais respostas.

### Os cinco padrões

| Padrão | Palavra-chave | Modelo | Exemplo (agente de atendimento) |
|---|---|---|---|
| **Ubíquo** | — | O `<sistema>` deve `<resposta>` | O agente deve citar o arquivo de política usado na resposta. |
| **Evento** | Quando | Quando `<gatilho>`, o `<sistema>` deve `<resposta>` | Quando o cliente pedir um atendente, o agente deve abrir um chamado. |
| **Estado** | Enquanto | Enquanto `<estado>`, o `<sistema>` deve `<resposta>` | Enquanto houver aprovação pendente, o agente não deve executar a ação. |
| **Opcional** | Onde | Onde `<funcionalidade existe>`, o `<sistema>` deve `<resposta>` | Onde o canal for WhatsApp, o agente deve limitar a resposta a 1.000 caracteres. |
| **Indesejado** | Se ... então | Se `<condição indesejada>`, então o `<sistema>` deve `<resposta>` | Se a ferramenta de pedidos falhar, então o agente deve informar o erro sem inventar dados. |

Padrões combinam: "Enquanto a conversa estiver em horário comercial, quando o cliente pedir um atendente, o agente deve transferir a conversa."

### Por que funciona com agentes

| Requisito vago | EARS |
|---|---|
| "O agente deve ser econômico" | "Se o total de tokens da conversa tiver atingido o orçamento, então o agente não deve fazer nova chamada à API." |
| "Tratar erros" | "Se a API devolver 429, então o cliente deve tentar de novo até 4 vezes, respeitando `retry-after`." |

A versão EARS tem gatilho, sistema e resposta observáveis, então vira um teste quase diretamente. O padrão "Indesejado" força a pergunta que mais falta em specs escritas às pressas: *o que acontece quando dá errado?*

> **Escrevendo em português**
>
> EARS é independente de idioma. Em português, "deve" e "não deve" fazem o papel de *shall*. Mantenha um sistema por requisito e uma resposta verificável. Se um requisito precisa de "e também", provavelmente são dois.
{: .tip }

## As ferramentas

### GitHub Spec Kit

Kit de código aberto do GitHub, que funciona com vários agentes (Copilot, Claude Code, Gemini CLI e outros). A CLI `specify init` cria a estrutura e instala comandos no agente:

| Comando | Produz |
|---|---|
| `/speckit.constitution` | `constitution.md`: princípios do projeto que valem para toda funcionalidade |
| `/speckit.specify` | `spec.md`: o quê e o porquê, sem tecnologia |
| `/speckit.plan` | `plan.md`: como, com a stack escolhida |
| `/speckit.tasks` | `tasks.md`: lista de tarefas acionáveis |
| `/speckit.implement` | A implementação, tarefa por tarefa |
| `/speckit.analyze` | Checagem de consistência entre spec, plano, tarefas e constituição |

A **constituição** é a contribuição característica do Spec Kit: princípios imutáveis (por exemplo, "toda funcionalidade tem teste antes do código") que o plano precisa respeitar. É o equivalente a um AGENTS.md (módulo 04) voltado para decisões de design.

### Kiro

IDE e CLI de agente da AWS. Cada spec fica em `.kiro/specs/<nome>/` com `requirements.md` (histórias e critérios em EARS), `design.md` e `tasks.md`. Destaques:

- **Requirements-first** ou **design-first**, conforme você saiba o objetivo ou a forma de construir.
- **Bugfix specs** para correções, e **Quick Spec** para gerar os três artefatos sem as aprovações entre fases.
- Tarefas organizadas num grafo de dependências e executadas em ondas.
- Testes baseados em propriedades derivados dos requisitos (no IDE).

### Claude Code, sem ferramenta extra

O fluxo recomendado nas boas práticas é **explorar, planejar, implementar, commitar**, com o plan mode separando exploração de execução. Para quando o requisito ainda não está claro, a documentação sugere pedir ao Claude que **entreviste você** até conseguir escrever a spec num `SPEC.md`, e então começar uma **sessão nova** para construir a partir dela, com contexto limpo e uma definição de pronto escrita.

A mesma spec serve depois para a revisão: um subagente revisor compara o diff com o `SPEC.md`, confere se cada requisito foi implementado e se os casos de borda têm teste.

| | Spec Kit | Kiro | Claude Code |
|---|---|---|---|
| Artefatos | constitution, spec, plan, tasks | requirements, design, tasks | `SPEC.md` livre |
| Formato dos requisitos | Livre, com modelos | EARS | Livre |
| Agente | Vários | Kiro | Claude |
| Peso | Médio a alto | Médio | Leve |

## Quando vale o custo

| Use SDD | Dispense |
|---|---|
| Funcionalidade com várias decisões em aberto | Correção pequena e óbvia |
| Pedido de cliente que precisa ser combinado antes | Mudança de uma linha |
| Trabalho longo ou em segundo plano, que precisa de definição de pronto | Exploração e protótipo descartável |
| Várias pessoas ou agentes no mesmo trabalho | Quando o esforço da spec supera o da mudança |

A própria documentação do Claude Code avisa que o plan mode tem custo, e Böckeler relata que as ferramentas se comportam muito diferente conforme o tamanho da tarefa: para um bug pequeno, gerar requisitos, design e tarefas é desproporcional. Kiro, por exemplo, tem um fluxo separado para bugs.

> **Riscos conhecidos**
>
> - **Revisão de markdown no lugar de código:** specs longas geradas pelo agente cansam quem revisa, e erros passam. Specs curtas e revisadas de verdade valem mais que specs completas.
> - **Spec drift:** código e spec divergem depois da entrega. Ou a spec é mantida (spec-anchored), ou é marcada como histórica.
> - **Falsa sensação de controle:** o agente pode ignorar parte da spec. Por isso os critérios de aceite precisam virar testes executáveis.
{: .warning }

## Verificação de conhecimento

<p class="pergunta">1. Reescreva em EARS: "o sistema deve lidar bem com timeouts da API".</p>
<details markdown="1"><summary>Ver resposta</summary>
Um exemplo: "Se uma chamada à API não responder em 2 minutos, então o cliente deve cancelá-la e tentar de novo até 4 vezes; se todas falharem, o agente deve informar o erro ao cliente sem alterar o histórico." Gatilho, sistema e resposta observáveis, então testável.
</details>

<p class="pergunta">2. Qual a diferença entre spec-first e spec-anchored?</p>
<details markdown="1"><summary>Ver resposta</summary>
Em spec-first, a spec guia a tarefa e pode ser descartada depois. Em spec-anchored, ela é mantida e atualizada junto com a funcionalidade, servindo de documentação viva. Spec-as-source, em que a spec é o único artefato editado, ainda é mais aspiração que prática.
</details>

<p class="pergunta">3. Um colega quer usar Spec Kit completo para corrigir um typo numa mensagem de erro. O que você diria?</p>
<details markdown="1"><summary>Ver resposta</summary>
Que o custo não compensa: constituição, spec, plano e tarefas para uma mudança óbvia de uma linha é desperdício. SDD é para trabalho com decisões em aberto ou que precisa de definição de pronto.
</details>

## Resumo

- SDD: a spec vem antes do código e é a fonte de verdade.
- Três artefatos encadeados: requisitos (o quê), design (como), tarefas (ordem), com rastreabilidade.
- EARS dá requisitos verificáveis com cinco padrões; "Se ... então" força pensar nas falhas.
- Spec Kit, Kiro e o fluxo do Claude Code são variações da mesma ideia.
- Vale para trabalho com decisões em aberto; para mudanças triviais, é custo sem retorno.

## Referências

- Böckeler, B. [Understanding Spec-Driven-Development: Kiro, spec-kit, and Tessl](https://martinfowler.com/articles/exploring-gen-ai/sdd-3-tools.html). martinfowler.com.
- Thoughtworks. [Technology Radar: Spec-driven development](https://www.thoughtworks.com/radar/techniques/spec-driven-development), nov. 2025.
- Mavin, A. et al. *Easy Approach to Requirements Syntax (EARS)*. IEEE RE'09, 2009. Resumo em [EARS (Wikipedia)](https://en.wikipedia.org/wiki/Easy_Approach_to_Requirements_Syntax).
- GitHub. [Spec Kit](https://github.github.com/spec-kit/) e [post de lançamento](https://github.blog/ai-and-ml/generative-ai/spec-driven-development-with-ai-get-started-with-a-new-open-source-toolkit/).
- Microsoft Learn. [Examine the GitHub Spec Kit](https://learn.microsoft.com/en-us/training/modules/spec-driven-development-github-spec-kit-enterprise-developers/3-examine-github-spec-kit).
- Kiro. [Specs](https://kiro.dev/docs/specs/) e [Feature specs](https://kiro.dev/docs/specs/feature-specs/).
- Anthropic. [Best practices for Claude Code](https://code.claude.com/docs/en/best-practices).
