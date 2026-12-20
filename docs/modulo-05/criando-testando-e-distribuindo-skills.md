---
title: Criando, testando e distribuindo skills
description: Como criar uma skill a partir de falhas observadas, a skill nova-aula passo a passo, testes de ativação e de resultado, versionamento, distribuição e segurança.
modulo: "Módulo 05 · Skills"
modulo_url: /modulo-05/
unidade: Unidade 2 de 2
atualizado: 2026-12-20
---

## Comece pela avaliação

A recomendação da Anthropic é começar por **avaliação**: rodar o agente em tarefas representativas, ver onde ele tropeça ou pede contexto, e construir a skill aos poucos para cobrir essas lacunas. Uma skill escrita "por precaução" tende a ensinar o que o modelo já sabe.

O processo:

```
1. Rode o agente em 3 a 5 tarefas reais, sem skill
2. Anote o que ele errou, perguntou ou fez de forma inconsistente
3. Escreva a skill cobrindo só isso
4. Rode as mesmas tarefas com a skill e compare
5. Observe como o agente usa a skill (o que lê, o que ignora) e ajuste
```

## Caso: a skill nova-aula

A [skill `nova-aula`](https://github.com/ejunior01/fde-lab/tree/main/.claude/skills/nova-aula) nasceu dos problemas reais que apareceram ao escrever este site:

| Problema observado | O que a skill passou a ter |
|---|---|
| A barra vertical escapada dentro de código numa tabela aparecia com a barra invertida | Armadilha documentada em `references/formato.md` e checagem no script |
| `- [ ]` não virava caixa de seleção | Idem |
| Links internos sem `relative_url` quebravam no GitHub Pages | Regra no formato e checagem de links no script |
| Âncoras com acento erradas | Checagem de âncoras no script |
| Código apresentado como funcional sem ter sido testado | Passo 4 do fluxo: "teste o código da página" |
| Números de preço e versão citados de memória | Passo 1: "nada de valores de memória" |

Cada linha da skill responde a uma falha. Por isso ela é curta: 22 linhas no corpo, com o detalhe em `references/formato.md` e a verificação em `scripts/verificar_site.py`.

### O script faz a parte mecânica

```
$ python3 .claude/skills/nova-aula/scripts/verificar_site.py
Site OK.
```

Ele gera o site com Jekyll e confere links internos, âncoras e artefatos de formatação. O agente roda e lê só a saída: sem o código no contexto, sem conferir link por link.

## Testando uma skill

Uma skill pode falhar de três formas, e cada uma pede um teste diferente.

### 1. Estrutura

O formato tem regras verificáveis: nome, tamanho da descrição, pasta com o mesmo nome, referências existentes. O padrão mantém uma ferramenta de validação de referência, o `skills-ref`. A checagem da `nova-aula` neste laboratório:

```
name válido: True
description: 263 caracteres (1 a 1024): True | sem tags XML: True
pasta = name: True
corpo: 22 linhas (< 500)
referências existem: ['references/formato.md'] True
```

### 2. Ativação

A skill ativa quando deve, e só quando deve? Monte duas listas de pedidos:

| Deve ativar | Não deve ativar |
|---|---|
| "Crie a aula do módulo 07" | "Corrija o bug no BuscaBm25" |
| "Monte uma página de estudo sobre embeddings" | "Explique o que é RAG" (pergunta, não página) |
| "Revise a unidade de MCP" | "Adicione um caso de eval no exemplo 03" |
| "Adicione uma unidade nova à trilha" | "Atualize o README do exemplo 07" |

Rode cada pedido numa sessão nova e anote se a skill foi carregada. Erros na primeira coluna pedem uma descrição com mais termos. Erros na segunda pedem limites mais claros.

### 3. Resultado

Com a skill ativada, o resultado ficou melhor? Use os mesmos critérios de um eval comum (módulo 08): uma lista de tarefas, o que cada resultado precisa ter, e comparação com e sem a skill.

> **Observe o uso real**
>
> A Anthropic recomenda acompanhar como o agente usa a skill na prática: que arquivos ele lê, em que ordem, o que ignora. Se ele sempre lê uma referência inteira para usar um parágrafo, divida a referência. Se nunca abre um arquivo, talvez ele não precise existir.
{: .tip }

## Versionamento

- **A skill mora no Git**, ao lado do código que ela descreve. Mudanças passam por pull request.
- **Use `metadata.versao`** e um registro de mudanças curto quando a skill for usada por outras equipes.
- **Mude a skill junto com o processo.** Se o formato das aulas muda, `references/formato.md` muda no mesmo commit.

## Distribuição

| Forma | Alcance | Como |
|---|---|---|
| **No repositório** | Quem trabalha no projeto | `.claude/skills/<nome>/` (Claude Code) ou a pasta equivalente de cada ferramenta |
| **Pessoal** | Você, em todos os projetos | Pasta de skills do usuário (por exemplo `~/.claude/skills/`) |
| **Plugins e marketplaces** | Times e comunidades | Empacotar skills com comandos, agentes e servidores MCP num plugin |
| **API** | Aplicações próprias | A API de Messages aceita skills, e o endpoint `/v1/skills` gerencia versões de skills personalizadas |
| **Padrão aberto** | Outras ferramentas | Ficando só nos campos do padrão, a mesma pasta funciona nas ferramentas compatíveis |

## Segurança

Uma skill pode conter **instruções** que o agente segue e **scripts** que ele executa. Instalar uma skill é confiar em quem a escreveu.

- **Instale só skills de fontes confiáveis**, e leia antes: o SKILL.md, as referências e, principalmente, os scripts.
- **Desconfie de skills que buscam dados externos** ou fazem requisições de rede: elas trazem para dentro conteúdo não confiável, uma perna da [tríade letal]({{ '/modulo-06/seguranca-no-mcp/' | relative_url }}#a-tríade-letal).
- **Restrinja ferramentas** quando a plataforma permitir (`allowed-tools`).
- **Fixe versões** de skills de terceiros e revise as atualizações, como faria com uma dependência de código.

## Experimento

> **Para fazer no laboratório**
>
> 1. Escreva uma skill `atendimento-de-troca` que ensina o fluxo de uma troca usando as ferramentas do servidor MCP do exemplo 07: consultar o pedido, buscar a política certa, verificar o prazo e, só com confirmação, abrir o chamado.
> 2. Monte as duas listas de ativação (deve e não deve) com 5 pedidos cada.
> 3. Rode no Claude Code com o servidor do exemplo 07 configurado e anote acertos e erros de ativação.
>
> Tente antes de olhar. Uma solução está em [`07-mcp-servidor/skills`](https://github.com/ejunior01/fde-lab/tree/main/07-mcp-servidor/skills), com as listas de ativação. O `testar` do exemplo 07 confere que cada consulta sugerida pela skill acha a política certa, e foi assim que um defeito da primeira versão apareceu: a consulta de garantia misturava prazo e procedimento.
{: .tip }

## Verificação de conhecimento

<p class="pergunta">1. Um colega escreveu uma skill com 30 regras gerais de "como escrever bem". O agente já escrevia bem antes. O que deu errado no processo?</p>
<details markdown="1"><summary>Ver resposta</summary>
A skill não nasceu de falhas observadas. Sem avaliar antes, ela ensina o que o modelo já sabe, ocupa contexto quando ativa e pode até competir com instruções mais importantes. O caminho é rodar tarefas reais, anotar os erros e cobrir só eles.
</details>

<p class="pergunta">2. Sua skill ativa em pedidos que não têm nada a ver com ela. Onde mexer?</p>
<details markdown="1"><summary>Ver resposta</summary>
Na descrição, que é o único critério de ativação. Torne-a mais específica, com o contexto exato de uso, e acrescente limites ("não use para..."). Depois confirme com a lista de pedidos que não devem ativar.
</details>

<p class="pergunta">3. Você encontrou uma skill útil num repositório público, com um script <code>setup.sh</code>. O que fazer antes de instalar?</p>
<details markdown="1"><summary>Ver resposta</summary>
Ler tudo, principalmente o script: o agente vai executá-lo com as suas permissões. Verifique se ele acessa a rede, lê arquivos sensíveis ou instala algo. Se for usar, fixe a versão e revise as atualizações.
</details>

## Resumo

- Comece pela avaliação: a skill cobre falhas observadas, não o que o modelo já sabe.
- Detalhes em referências, trabalho mecânico em scripts, corpo curto.
- Teste estrutura, ativação (deve e não deve) e resultado.
- Versione no Git, junto do que a skill descreve.
- Skills executam código e trazem instruções: só de fontes confiáveis, lidas antes.

## Referências

- Anthropic. [Equipping agents for the real world with Agent Skills](https://www.anthropic.com/engineering/equipping-agents-for-the-real-world-with-agent-skills).
- Anthropic. [Skill authoring best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices).
- Anthropic. [Introducing Agent Skills](https://www.anthropic.com/research/skills). API e endpoint `/v1/skills`.
- [agentskills.io: especificação](https://agentskills.io/specification) e [repositório com o skills-ref](https://github.com/agentskills/agentskills).
- Código: [skill nova-aula](https://github.com/ejunior01/fde-lab/tree/main/.claude/skills/nova-aula).
