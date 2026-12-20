---
title: Captura, curadoria e busca
description: Como capturar conhecimento em notas atômicas com metadados, organizá-las por tipo, evitar duplicatas e combinar busca textual e semântica numa base compartilhada por pessoas e agentes.
modulo: "Módulo 10 · Second Brain"
modulo_url: /modulo-10/
unidade: Unidade 1 de 2
atualizado: 2026-12-20
---

## O que guardar

O teste de uma nota é o mesmo de uma linha de AGENTS.md (módulo 04): **alguém, pessoa ou agente, vai precisar disso e não tem como deduzir sozinho?**

| Guarde | Não guarde |
|---|---|
| Por que uma decisão foi tomada, e o que foi descartado | O que o código já mostra |
| Procedimentos que se repetem (trocar de modelo, abrir um cliente novo) | Estado do trabalho de hoje |
| Conceitos que o time usa com um sentido próprio | Cópias de documentação oficial (aponte para ela) |
| Referências curtas que se consultam muito | Segredos e dados pessoais |

## Notas atômicas e tipadas

Duas ideias antigas funcionam muito bem com agentes:

- **Uma nota, um assunto.** É o princípio das notas atômicas do Zettelkasten de Niklas Luhmann. Para a busca, uma nota atômica é um trecho perfeito: não precisa de chunking (módulo 09), e o resultado já é a resposta inteira.
- **Um tipo por nota**, inspirado no Diátaxis de Daniele Procida, que separa a documentação em tutoriais, guias práticos, referência e explicação, cada um escrito de um jeito e para uma necessidade.

O exemplo 10 usa quatro tipos:

| Tipo | Responde | Paralelo |
|---|---|---|
| `decisao` | Por que fizemos assim? | ADR (Architecture Decision Record), de Michael Nygard |
| `procedimento` | Como faço isso? | Guia prático (how-to) do Diátaxis |
| `conceito` | O que isso significa aqui? | Explicação do Diátaxis |
| `referencia` | Qual é o valor, a regra, a lista? | Referência do Diátaxis |

Tipar permite filtrar a busca (`tipo: procedimento` quando o agente precisa executar algo) e escrever cada nota com a estrutura certa: uma decisão tem contexto, decisão e consequências; um procedimento tem passos numerados.

## Metadados: o que faz uma nota ser confiável

```markdown
---
titulo: Usar cache de prompt no atendimento
tipo: decisao
tags: [custos, claude-api, atendimento]
fonte: modulo-01 do fde-lab
autor: edvan
status: aprovada
atualizado: 2026-12-01
revisar_em: 2027-06-01
---
```

| Campo | Para quê |
|---|---|
| `fonte` | Saber de onde veio e conferir. Obrigatória no exemplo 10: nota sem fonte é boato |
| `autor` | Saber quem escreveu, pessoa ou agente |
| `status` | Separar o que foi revisado (`aprovada`) do que só foi proposto (`rascunho`) |
| `atualizado` e `revisar_em` | Saber se ainda vale. A unidade 2 trata do ciclo de vida |
| `tags` | Ajudar a busca e a navegação |

Front matter em Markdown tem uma vantagem prática: o mesmo arquivo é legível por pessoas, versionável no Git, editável em qualquer editor (Obsidian, VS Code) e trivial de processar por código.

## Captura e ingestão

| Origem | Como entra | Cuidado |
|---|---|---|
| Pessoa escrevendo | Arquivo novo na pasta, revisado por pull request | — |
| Decisão em reunião ou conversa | Pessoa ou agente resume numa nota de `decisao` | Registrar a fonte (data, quem decidiu) |
| Agente depois de resolver algo difícil | Ferramenta `notas_criar`, como rascunho | Curadoria antes de valer (unidade 2) |
| Documento existente | Ingestão em lote: dividir por assunto, gerar metadados | Não copiar documentação oficial; apontar |

A captura feita por agentes é a que mais cresce, e a mais perigosa: o agente pode registrar algo errado com toda a confiança, ou ser induzido a registrar uma instrução maliciosa. Por isso, no exemplo 10, nada do que um agente escreve vale antes de uma pessoa aprovar.

## Curadoria e organização

Curadoria é o que impede a base de virar um depósito:

- **Sem duplicatas.** O exemplo 10 recusa uma nota nova cujo nome de arquivo **ou** título normalizado já exista. A primeira versão checava só o nome de arquivo, e o teste mostrou o defeito: uma nota com o mesmo título e outro nome passava. Duas notas sobre o mesmo assunto acabam divergindo.
- **Atualizar em vez de duplicar.** A mensagem de recusa orienta o agente a ler a nota existente e propor uma atualização.
- **Pastas rasas, metadados ricos.** Hierarquias profundas de pastas obrigam a escolher um único lugar para cada nota. Tipo e tags permitem vários recortes ao mesmo tempo.
- **Links entre notas** quando uma decisão depende de outra, como os `[[links]]` do Obsidian.

## Busca textual e semântica

As técnicas do [módulo 09]({{ '/modulo-09/busca-hibrida-e-reranking/' | relative_url }}) valem aqui, com uma simplificação: como as notas são atômicas, cada nota é um trecho.

| Busca | Acerta | Erra |
|---|---|---|
| Textual (BM25) | Termos exatos: nomes de variáveis, códigos, siglas (`LOJA_ORCAMENTO_TOKENS`) | Sinônimos e paráfrases |
| Semântica (embeddings) | Paráfrases: "quanto custa reaproveitar o prompt" acha a nota de cache | Termos raros e exatos |
| Híbrida (RRF) | Os dois | Custa um índice a mais |

O exemplo 10 usa só BM25 (o mesmo do exemplo 03), com título e tags somados ao texto. Funciona bem para uma base pequena, e tem um teste:

```
$ dotnet run -- buscar "quanto custa ler do cache"
4.40  [decisao-cache-de-prompt] Usar cache de prompt no atendimento (decisao)
```

Para uma base grande, ou com consultas muito parafraseadas, o caminho é acrescentar embeddings e combinar as duas listas com RRF, exatamente como na unidade de busca híbrida do módulo 09.

> **A busca devolve só o que foi aprovado**
>
> Rascunhos ficam fora dos resultados por padrão. Um agente que pergunta "como trocamos de modelo?" recebe só procedimentos revisados por uma pessoa.
{: .important }

## Verificação de conhecimento

<p class="pergunta">1. Por que notas atômicas facilitam a busca para agentes?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque cada nota já é um trecho com um assunto só: não precisa ser dividida em chunks, o resultado da busca é a resposta inteira, e o título e as tags descrevem exatamente o conteúdo.
</details>

<p class="pergunta">2. Um agente quer registrar "o prazo de troca é 30 dias" sem fonte. O que o exemplo 10 faz, e por quê?</p>
<details markdown="1"><summary>Ver resposta</summary>
Recusa a nota: a fonte é obrigatória. E, mesmo com fonte, a nota entraria como rascunho, fora das buscas até uma pessoa aprovar. Aqui ela estaria errada: a política diz 7 dias para arrependimento e 30 para troca de tamanho ou cor.
</details>

<p class="pergunta">3. Quando a busca semântica vale o custo de um índice de embeddings?</p>
<details markdown="1"><summary>Ver resposta</summary>
Quando a base cresce e as consultas usam palavras diferentes das notas (paráfrases, sinônimos). Para termos exatos (códigos, nomes de variáveis), BM25 continua melhor, por isso a combinação híbrida é o padrão em bases grandes.
</details>

## Resumo

- Guarde o que ninguém consegue deduzir: o porquê, os procedimentos, os conceitos do time.
- Notas atômicas e tipadas (decisão, procedimento, conceito, referência).
- Metadados de confiança: fonte, autor, status, datas.
- Curadoria: sem duplicatas, atualizar em vez de duplicar, aprovação antes de valer.
- BM25 para bases pequenas; híbrida quando a base e as paráfrases crescem.

## Referências

- Procida, D. [Diátaxis](https://diataxis.fr/).
- Nygard, M. [Documenting Architecture Decisions](https://cognitect.com/blog/2011/11/15/documenting-architecture-decisions). 2011.
- Ahrens, S. *How to Take Smart Notes*. 2017. Sobre o Zettelkasten de Luhmann.
- Forte, T. *Building a Second Brain*. 2022.
- Código: [exemplo 10](https://github.com/ejunior01/fde-lab/tree/main/10-segundo-cerebro).
