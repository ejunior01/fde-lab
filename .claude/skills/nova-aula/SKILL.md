---
name: nova-aula
description: Cria ou atualiza uma unidade de estudo no site docs/ do fde-lab, no formato do Microsoft Learn, com fontes, verificação de conhecimento e navegação. Use quando pedirem uma aula, unidade, módulo ou página nova da trilha de IA, ou para revisar uma página existente.
license: MIT
metadata:
  autor: ejunior01
  versao: "1.0"
---

# Nova aula no site fde-lab

## Fluxo

1. **Pesquise antes de escrever.** Fontes oficiais (Anthropic, Microsoft, especificações) e acadêmicas. Anote URLs e números exatos. Nada de valores de memória para preços, versões ou limites.
2. **Escreva a página** em `docs/modulo-NN/<slug>.md`, seguindo [references/formato.md](references/formato.md).
3. **Ligue a página ao código.** Toda aula se conecta a pelo menos um exemplo do laboratório (`01-` a `07-`) ou propõe um experimento nele.
4. **Teste o código da página.** Todo trecho de C#, SQL ou comando que a página apresenta como funcional precisa ter sido compilado ou executado.
5. **Atualize a navegação** em `docs/_data/nav.yml` e a tabela de módulos em `docs/index.md`.
6. **Verifique o site:** `python3 .claude/skills/nova-aula/scripts/verificar_site.py`. Corrija tudo o que ele apontar.

## Regras de conteúdo

- Português do Brasil, frases curtas, termos técnicos explicados na primeira vez.
- Paráfrase, não cópia: nenhum trecho longo das fontes.
- Números com fonte e data. Panoramas que mudam rápido levam um aviso.
- Verificação de conhecimento com 3 ou 4 perguntas aplicadas ao cenário do aluno (atendimento, WhatsApp, .NET), com resposta em `<details>`.

## Quando não usar

Para mudanças só de código nos exemplos, siga o `AGENTS.md`. Esta skill é para o site.
