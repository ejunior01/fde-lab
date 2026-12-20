---
title: Anatomia de uma skill e progressive disclosure
description: A estrutura de uma Agent Skill, os campos do SKILL.md, os três níveis de carregamento, scripts, referências e assets, gatilhos e composição com MCP.
modulo: "Módulo 05 · Skills"
modulo_url: /modulo-05/
unidade: Unidade 1 de 2
atualizado: 2026-12-20
---

A Anthropic descreve a motivação assim: em vez de construir um agente especializado para cada domínio, construir agentes gerais e dar a eles **conhecimento procedural** empacotado, como um guia de integração para um funcionário novo. Esse pacote é uma skill.

Lançado em outubro de 2025 para os produtos Claude, o formato foi publicado como **padrão aberto** em dezembro de 2025, no site agentskills.io, e hoje é suportado por dezenas de ferramentas de agentes.

## A estrutura

Uma skill é uma pasta com, no mínimo, um arquivo `SKILL.md`:

```
nova-aula/
├── SKILL.md              obrigatório: metadados + instruções
├── references/           opcional: documentação lida sob demanda
│   └── formato.md
├── scripts/              opcional: código executável
│   └── verificar_site.py
└── assets/               opcional: modelos, imagens, dados
```

### O SKILL.md

```markdown
---
name: nova-aula
description: Cria ou atualiza uma unidade de estudo no site docs/ do fde-lab, no formato do
  Microsoft Learn, com fontes, verificação de conhecimento e navegação. Use quando pedirem uma
  aula, unidade, módulo ou página nova da trilha de IA, ou para revisar uma página existente.
license: MIT
metadata:
  autor: ejunior01
  versao: "1.0"
---

# Nova aula no site fde-lab

## Fluxo
1. Pesquise antes de escrever...
```

### Os campos

| Campo | Obrigatório | Regras |
|---|---|---|
| `name` | Sim | Até 64 caracteres. Letras minúsculas, números e hífens, sem começar ou terminar com hífen nem hífens duplos. Deve ser igual ao nome da pasta |
| `description` | Sim | De 1 a 1.024 caracteres. Diz **o que** a skill faz e **quando** usar |
| `license` | Não | Licença ou arquivo de licença |
| `compatibility` | Não | Requisitos de ambiente (por exemplo, Python, pacotes) |
| `metadata` | Não | Pares chave-valor livres (autor, versão) |
| `allowed-tools` | Não, experimental | Lista de ferramentas que a skill pode usar |

Nos produtos da Anthropic, o `name` também não pode conter as palavras "anthropic" ou "claude", e nenhum dos dois campos pode ter tags XML. Algumas ferramentas aceitam campos extras próprios. Para uma skill portável, fique nos campos do padrão.

## Progressive disclosure: os três níveis

É o princípio central do formato. A Anthropic compara a um manual bem organizado: primeiro o índice, depois os capítulos, por fim os apêndices.

| Nível | O que é carregado | Quando | Custo |
|---|---|---|---|
| **1. Metadados** | `name` e `description` de **todas** as skills instaladas | No início da sessão, no prompt de sistema | Cerca de 100 tokens por skill |
| **2. Instruções** | O corpo do SKILL.md | Quando o agente decide que a skill é relevante | Recomendado abaixo de 5 mil tokens |
| **3. Recursos** | Arquivos de `references/`, `scripts/`, `assets/` | Só quando as instruções mandam | Praticamente ilimitado |

Consequências:

- Dá para instalar dezenas ou centenas de skills sem lotar o contexto, porque só os metadados ficam sempre presentes.
- Conteúdo que não é usado não custa nada.
- **Scripts podem ser executados sem serem lidos.** O agente roda `verificar_site.py` e recebe só a saída, sem colocar o código no contexto.

> **Rules × skills**
>
> Regras (módulo 04) são nível 2 permanente: o conteúdo entra sempre. Skills mantêm só o nível 1 permanente. Se uma instrução vale para toda tarefa, é regra. Se vale para um tipo de tarefa, é skill.
{: .tip }

## Scripts, referências e assets

| Pasta | Para quê | Exemplo na `nova-aula` |
|---|---|---|
| `references/` | Documentação detalhada que nem toda execução precisa | `formato.md`: front matter, caixas de nota, armadilhas do Jekyll |
| `scripts/` | Operações determinísticas, repetitivas ou frágeis demais para o modelo refazer | `verificar_site.py`: gera o site e confere links, âncoras e artefatos |
| `assets/` | Modelos, imagens, dados usados na saída | (não tem) |

Duas recomendações do padrão:

- **Referências a um nível de profundidade.** O SKILL.md aponta para os arquivos, e os arquivos não apontam para outros arquivos. Cadeias longas fazem o agente se perder.
- **Corpo do SKILL.md enxuto.** A recomendação da Anthropic é ficar abaixo de 500 linhas. O que passar disso vira referência.

> **Por que um script, e não instruções?**
>
> Conferir centenas de links e âncoras é trabalho mecânico. Feito pelo modelo, gasta tokens e pode errar. Feito por um script, é exato, rápido e de graça em contexto. Regra prática: se você escreveria um script para fazer isso à mão, a skill também deve ter um.
{: .note }

## Gatilhos: a descrição é o roteador

O agente decide usar uma skill **só pelo nível 1**: o nome e a descrição. Tudo sobre "quando usar" precisa estar na descrição, não no corpo.

| Descrição fraca | Descrição forte |
|---|---|
| "Ajuda com documentação" | "Cria ou atualiza uma unidade de estudo no site docs/ do fde-lab... Use quando pedirem uma aula, unidade, módulo ou página nova da trilha de IA, ou para revisar uma página existente." |
| "Processa dados" | "Extrai texto e tabelas de PDFs, preenche formulários e junta documentos. Use quando o usuário mencionar PDFs, formulários ou extração de documentos." |

Uma descrição forte tem:

1. **O que faz**, com verbos e objetos concretos.
2. **Quando usar**, com as palavras que o usuário provavelmente vai dizer.
3. **Limites**, quando há risco de confusão com outra skill ("não use para...").

Os erros simétricos são **não ativar** quando deveria (descrição vaga ou sem os termos do usuário) e **ativar demais** (descrição ampla, que sequestra tarefas de outras skills).

## Composição

Skills combinam com outras peças:

| Combinação | Como funciona |
|---|---|
| **Skill + MCP** | O servidor MCP dá o **acesso** (ferramentas, dados). A skill dá o **procedimento** (em que ordem chamar, como interpretar, o que verificar). Exemplo: o servidor do exemplo 07 expõe `pedidos_consultar`, e uma skill "atendimento-de-troca" ensina o fluxo completo de uma troca |
| **Skill + skill** | Uma tarefa pode ativar várias. A skill de aula usa a de criação de gráficos, por exemplo |
| **Skill + regras** | A regra raiz aponta para a skill ("para criar uma aula, use a skill `nova-aula`"), como no CLAUDE.md do fde-lab |
| **Skill + subagente** | Algumas ferramentas permitem rodar a skill num contexto separado, devolvendo só o resultado |

## Verificação de conhecimento

<p class="pergunta">1. Uma skill tem um SKILL.md de 2 mil linhas com todos os detalhes. O que está errado, e como corrigir?</p>
<details markdown="1"><summary>Ver resposta</summary>
O corpo inteiro entra no contexto quando a skill ativa, e passa muito da recomendação (menos de 500 linhas). Deixe no SKILL.md o fluxo e as regras essenciais, e mova os detalhes para arquivos em `references/`, carregados só quando a etapa precisa.
</details>

<p class="pergunta">2. A skill nunca é ativada quando o usuário pede "monte uma página de estudo sobre RAG". A descrição diz "Gera conteúdo educacional". O que mudar?</p>
<details markdown="1"><summary>Ver resposta</summary>
A descrição é vaga e não tem as palavras do usuário. Diga o que faz e quando usar, com os termos prováveis: "aula", "unidade", "página de estudo", "módulo da trilha", "site docs/". O agente decide só pelo nome e pela descrição.
</details>

<p class="pergunta">3. Você tem um servidor MCP com as ferramentas do ERP de um cliente. Por que criar também uma skill?</p>
<details markdown="1"><summary>Ver resposta</summary>
O MCP dá acesso às ferramentas, mas não ensina o processo do cliente: em que ordem consultar, quais regras de negócio aplicar, como validar o resultado. A skill empacota esse conhecimento procedural, e só entra no contexto quando a tarefa pede.
</details>

## Resumo

- Uma skill é uma pasta com SKILL.md (obrigatório) e, opcionalmente, scripts, referências e assets.
- Só `name` e `description` são obrigatórios, e a descrição decide quando a skill ativa.
- Progressive disclosure: metadados sempre, instruções quando relevante, recursos quando necessário.
- Scripts fazem o trabalho determinístico sem gastar contexto.
- MCP dá acesso, skill dá procedimento.

## Referências

- Anthropic. [Equipping agents for the real world with Agent Skills](https://www.anthropic.com/engineering/equipping-agents-for-the-real-world-with-agent-skills).
- Anthropic. [Agent Skills overview](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/overview) e [best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices).
- [agentskills.io](https://agentskills.io/) e [especificação](https://agentskills.io/specification).
- Anthropic. [Building agents with Skills](https://claude.com/blog/building-agents-with-skills-equipping-agents-for-specialized-work).
