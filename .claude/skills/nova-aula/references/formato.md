# Formato de uma unidade

## Front matter

```yaml
---
title: Título da unidade
description: Uma frase com o que a unidade cobre (vai para o <meta> e para os cartões).
modulo: "Módulo NN · Nome"
modulo_url: /modulo-NN/
unidade: Unidade X de Y
atualizado: AAAA-MM-DD
---
```

O layout já mostra o título, a unidade, o tempo de leitura e a data. Não repita o título como `# H1`.

## Estrutura

1. Parágrafo de abertura: o que a unidade resolve, sem preâmbulo.
2. Seções `##` (viram o índice "Neste artigo"). Subseções `###`.
3. `## Experimento` (quando houver código para rodar).
4. `## Verificação de conhecimento`.
5. `## Resumo` em tópicos.
6. `## Referências` com links.

## Caixas de nota

```markdown
> **Título curto**
>
> Texto.
{: .note }
```

Classes: `.note` (informação), `.tip` (dica prática), `.important` (não pode passar batido), `.warning` (risco).

## Pergunta com resposta escondida

```html
<p class="pergunta">1. Pergunta?</p>
<details markdown="1"><summary>Ver resposta</summary>
Resposta.
</details>
```

## Links internos

Sempre com `relative_url`: `{{ '/modulo-01/' | relative_url }}`. Âncoras usam o id gerado do título, com acentos (por exemplo `#por-que-mais-contexto-não-é-melhor`).

## Armadilhas conhecidas

- `\|` dentro de código numa tabela aparece com a barra. Reescreva sem o pipe.
- Listas de tarefas `- [ ]` não viram caixas. Use `- ☐`.
- `{{` dentro de blocos de código é lido pelo Liquid. Envolva com `{% raw %}` se precisar.
