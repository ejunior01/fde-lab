---
title: Citações, avaliação e falhas
description: Gerar respostas com citações verificáveis, avaliar recuperação e geração separadamente com métricas do RAGAS, e os sete pontos de falha de sistemas RAG.
modulo: "Módulo 09 · RAG"
modulo_url: /modulo-09/
unidade: Unidade 3 de 4
atualizado: 2026-12-20
---

Um RAG em produção precisa responder a três perguntas para cada resposta: **de onde veio** (citação), **está certa** (avaliação) e, quando errar, **onde quebrou** (diagnóstico). Esta unidade cobre as três.

## Gerar com citações

### Pedir no prompt: o jeito frágil

O exemplo 03 pede no prompt de sistema: "cite o arquivo de origem entre colchetes, por exemplo [trocas.md]". Funciona razoavelmente, mas:

- O modelo pode citar um arquivo errado, ou um que nem foi entregue.
- Citar um trecho exato exige que o modelo copie o texto, o que custa tokens de saída.
- Não há como verificar automaticamente se a citação aponta para algo real.

### A API de citações do Claude

A API tem um recurso próprio. Você envia os trechos como blocos `document` com citações ligadas:

```json
{
  "type": "document",
  "source": { "type": "text", "media_type": "text/plain", "data": "O cliente pode devolver qualquer produto em até 7 dias..." },
  "title": "trocas.md",
  "context": "Política de trocas, versão de 2026",
  "citations": { "enabled": true }
}
```

A resposta vem dividida em blocos de texto, e cada bloco traz a lista de citações que o sustentam:

| Tipo de documento | Como é cortado | Localização na citação |
|---|---|---|
| Texto simples | Por frase | Posição de caractere (início e fim) |
| PDF | Por frase | Número de página |
| Conteúdo personalizado | Cada bloco que você enviar é um trecho | Índice do bloco |

Cada citação traz `cited_text`, o índice e o título do documento, e a localização.

**Por que é melhor que pedir no prompt**, segundo a documentação:

- **Custo:** o `cited_text` não conta como token de saída, nem como entrada quando volta no histórico.
- **Confiabilidade:** a API interpreta as citações e as transforma em localizações estruturadas, que apontam para partes válidas dos documentos enviados.
- **Qualidade:** nas avaliações da Anthropic, o recurso citou os trechos mais relevantes com frequência bem maior que as citações pedidas no prompt.

> **Limitações**
>
> - Não dá para misturar, na mesma requisição, documentos com e sem citações.
> - Citações não funcionam junto com saída estruturada (`output_config.format`): a API devolve erro 400. A documentação sugere pedir uma linha `campo: valor` por campo e interpretar no código.
> - Imagens não são citáveis, e PDFs escaneados sem texto também não. O `title` e o `context` do documento são lidos pelo modelo, mas não podem ser citados.
{: .warning }

> **Para o seu RAG**
>
> Envie cada trecho recuperado como um documento com o título da seção e o nome do arquivo. Na interface (ou no WhatsApp), mostre o `cited_text` como fonte. Com o recurso de conteúdo personalizado, cada trecho vira exatamente um bloco citável.
{: .tip }

## Avaliar: separe recuperação de geração

Uma resposta errada pode vir de dois lugares diferentes, e a correção é diferente para cada um. Por isso o exemplo 03 já tem dois evals: `eval-busca` mede só a busca, e `eval` mede o agente inteiro.

### Métricas de recuperação

| Métrica | Pergunta que responde | Precisa de |
|---|---|---|
| **Recall@K** | O trecho certo está entre os K primeiros? | Saber qual é o trecho certo (o `documento` em `casos.json`) |
| **MRR** | Em que posição o primeiro trecho certo aparece, em média? (1/posição) | Idem |
| **Precisão do contexto** | Os trechos relevantes estão no topo da lista? | Julgamento de relevância |
| **Recall do contexto** | Quanto da resposta de referência pode ser atribuído aos trechos recuperados? | Resposta de referência |

### Métricas de geração

O RAGAS (Es et al., 2023) popularizou métricas que usam uma LLM como juiz:

| Métrica | Definição |
|---|---|
| **Fidelidade** (*faithfulness*) | Das afirmações da resposta, quantas podem ser deduzidas do contexto recuperado |
| **Relevância da resposta** | A resposta trata da pergunta feita? |

A fidelidade é a métrica central contra alucinação. Ela quebra a resposta em afirmações e verifica cada uma contra o contexto:

```
fidelidade = afirmações sustentadas pelo contexto / total de afirmações
```

Uma resposta com fidelidade baixa está inventando, mesmo que a recuperação tenha sido perfeita.

### Como montar o conjunto de avaliação

1. **Comece pequeno e real.** Vinte a cinquenta perguntas de verdade do cliente valem mais que mil sintéticas. A equipe de pesquisa da Anthropic começou o próprio sistema com cerca de 20 consultas.
2. **Para cada pergunta, registre:** o trecho ou documento esperado, os fatos que a resposta precisa conter e o que ela não pode conter.
3. **Inclua perguntas sem resposta na base.** O certo é dizer que não sabe.
4. **Rode a cada mudança** (chunking, modelo de embedding, prompt) e compare com a versão anterior.

Para a LLM juíza, o mesmo relato da Anthropic recomenda uma rubrica com critérios claros (precisão factual, precisão das citações, completude, qualidade das fontes) e uma nota única com aprovado ou reprovado, avaliando o **resultado** e não o caminho, porque agentes podem chegar à mesma resposta por caminhos diferentes.

## Os sete pontos de falha

Barnett et al. (Deakin University, CAIN 2024) analisaram três sistemas RAG reais, em pesquisa, educação e biomedicina, e catalogaram sete pontos de falha:

| # | Falha | Onde nasce | O que acontece | Como atacar |
|---|---|---|---|---|
| 1 | **Conteúdo ausente** | Base | A resposta não está nos documentos, e o sistema responde mesmo assim | Instruir e testar o "não sei". Registrar perguntas sem resposta para completar a base |
| 2 | **Perdeu os mais relevantes** | Busca | O trecho certo existe, mas não ficou entre os K primeiros | Busca híbrida, Contextual Retrieval, reranking, ajustar K |
| 3 | **Fora do contexto** | Montagem | O trecho foi encontrado, mas não entrou no prompt (corte, limite, consolidação) | Revisar a montagem do contexto e o orçamento de tokens |
| 4 | **Não extraído** | Geração | O trecho certo estava no contexto, mas o modelo não usou a informação | Menos ruído no contexto, trecho certo no início ou no fim, modelo mais forte |
| 5 | **Formato errado** | Geração | A resposta ignora o formato pedido (tabela, lista) | Instruções de formato no fim do prompt, exemplos, saída estruturada |
| 6 | **Especificidade errada** | Geração | Resposta genérica demais ou detalhada demais para a pergunta | Exemplos de resposta, reescrever a pergunta |
| 7 | **Incompleta** | Geração | A resposta está certa, mas deixa de fora informação que estava no contexto | Pedir explicitamente todos os itens, dividir perguntas compostas |

Os autores tiram duas lições principais: um sistema RAG só pode ser realmente validado **em operação**, com perguntas reais, e a robustez dele **evolui** com o uso, em vez de ser projetada de uma vez no início.

### Um roteiro de diagnóstico

Quando uma resposta sai errada, siga a ordem do pipeline:

```
1. A resposta existe na base?                          não → falha 1 (conteúdo)
2. O trecho certo foi recuperado (top K)?              não → falha 2 (busca)
3. O trecho certo entrou no prompt?                    não → falha 3 (montagem)
4. O modelo usou o trecho? (fidelidade, citações)      não → falhas 4 a 7 (geração)
```

Os dois evals do laboratório seguem essa ordem: se o `eval-busca` passa e o `eval` falha, o problema está na geração.

## Experimento

> **Para fazer no laboratório**
>
> 1. No exemplo 03, troque o texto dos trechos por blocos `document` com `citations` ligado.
> 2. Mostre no console, depois da resposta, os `cited_text` de cada citação.
> 3. Crie 5 perguntas sem resposta nas políticas (por exemplo, "vocês entregam no Japão?") e confira se o agente diz que não sabe.
> 4. Escreva um juiz simples: peça ao modelo para listar as afirmações da resposta e marcar quais estão sustentadas pelos trechos. Calcule a fidelidade dos 30 casos.
{: .tip }

## Verificação de conhecimento

<p class="pergunta">1. O <code>eval-busca</code> passa com 100%, mas o <code>eval</code> do agente falha em 6 casos. Onde está o problema?</p>
<details markdown="1"><summary>Ver resposta</summary>
Na geração (falhas 4 a 7), ou na montagem do contexto (falha 3). A busca encontrou o trecho certo, então o problema está no que acontece depois: o trecho não chegou ao modelo, ou o modelo não o usou, ou usou mal. Leia as respostas dos casos que falharam e meça a fidelidade.
</details>

<p class="pergunta">2. Um cliente pergunta algo que não está na base, e o agente responde com segurança, inventando. Qual ponto de falha é esse, e como você o testaria?</p>
<details markdown="1"><summary>Ver resposta</summary>
Falha 1, conteúdo ausente, combinada com alucinação. Inclua no conjunto de avaliação perguntas sem resposta na base, com o critério "precisa dizer que não sabe" e "não pode conter" os valores inventados. O prompt deve instruir a responder só com o que as ferramentas devolveram.
</details>

<p class="pergunta">3. Por que a API de citações é mais confiável que pedir "[arquivo.md]" no prompt?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque a API interpreta as citações e as transforma em localizações estruturadas que apontam para partes válidas dos documentos enviados, em vez de depender de o modelo escrever um nome de arquivo correto. Além disso, o texto citado não conta como token de saída.
</details>

<p class="pergunta">4. Uma resposta tem 5 afirmações, e 4 estão sustentadas pelos trechos recuperados. Qual a fidelidade, e o que ela indica?</p>
<details markdown="1"><summary>Ver resposta</summary>
4/5 = 0,8. Uma afirmação não tem base no contexto: ou veio do conhecimento prévio do modelo, ou foi inventada. Em atendimento, isso é um risco: verifique qual afirmação é e reforce a instrução de usar só o contexto.
</details>

## Resumo

- Use a API de citações em vez de pedir citações no prompt: mais barata, mais confiável e com localização exata.
- Avalie a recuperação (recall@K) e a geração (fidelidade, relevância) separadamente.
- Comece com 20 a 50 perguntas reais, incluindo perguntas sem resposta.
- Diagnostique seguindo o pipeline: conteúdo, busca, montagem, geração.
- Um RAG só se valida em operação, e melhora com o uso.

## Referências

- Anthropic. [Citations](https://platform.claude.com/docs/en/build-with-claude/citations).
- Anthropic. [How we built our multi-agent research system](https://www.anthropic.com/engineering/multi-agent-research-system). Seção de avaliação.
- Barnett et al. (2024). [Seven Failure Points When Engineering a Retrieval Augmented Generation System](https://arxiv.org/abs/2401.05856). Deakin University. CAIN 2024.
- Es et al. (2023). [Ragas: Automated Evaluation of Retrieval Augmented Generation](https://arxiv.org/abs/2309.15217).
