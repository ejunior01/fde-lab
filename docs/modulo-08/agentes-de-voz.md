---
title: Agentes de voz
description: A arquitetura em cascata de um agente de voz (reconhecimento, agente, síntese), o orçamento de latência, fala frase a frase, interrupção, números falados, fallback para teclado e o que só aparece testando com áudio de verdade.
modulo: "Módulo 08 · Construção de agentes"
modulo_url: /modulo-08/
unidade: Unidade 7 de 8
atualizado: 2026-12-20
---

Um agente de voz é um agente com dois tradutores nas pontas: um que transforma fala em texto e outro que transforma texto em fala. A arquitetura mais comum é a **em cascata**, que a Twilio descreve como transcrever a fala, processar a transcrição num LLM e sintetizar os tokens resultantes em áudio.

```
fala ─> fim da fala (VAD) ─> reconhecimento ─> normalização ─> agente (streaming) ─> frases ─> texto para fala ─> síntese ─> áudio
                                                                                     └── a próxima frase é sintetizada enquanto a atual toca
```

O código é o [exemplo 12](https://github.com/ejunior01/fde-lab/tree/main/12-agente-voz), com **Whisper** (reconhecimento) e **Piper** (voz neural em português) rodando na máquina, sem serviço pago.

## O orçamento de latência

Em texto, esperar dois segundos é normal. Ao telefone, é constrangedor. O estudo clássico de Stivers e colegas, com dez línguas, mostrou que as pessoas respondem em torno de 200 milissegundos depois que a outra termina de falar, com pouca variação entre culturas.

A medida que importa num agente de voz não é o tempo até o primeiro token do modelo, mas o **tempo até o primeiro áudio**: do fim da fala da pessoa até ela ouvir a resposta. Esse tempo é a soma das etapas:

| Etapa | O que consome |
|---|---|
| Detecção do fim da fala | Esperar o silêncio que indica que a pessoa terminou |
| Reconhecimento | Transcrever o áudio |
| Agente | Até a primeira frase completa |
| Síntese | Até o primeiro pedaço de áudio |
| Rede e telefonia | Ida e volta do áudio |

Uma referência comum é ficar abaixo de 1 segundo entre o fim da fala e o primeiro áudio, porque atrasos maiores soam lentos.

### Medido no laboratório

| Etapa | 2 CPUs, sem GPU |
|---|---|
| Reconhecimento (Whisper base, cerca de 3 s de fala) | 1,6 a 1,8 s |
| Até o primeiro áudio | 2,4 a 2,8 s |

Bem acima da meta, por um motivo claro: o reconhecimento sozinho já passa de 1 segundo. Os caminhos são reconhecimento em streaming (transcrever enquanto a pessoa fala), GPU ou serviço especializado, e um modelo de linguagem rápido.

### Falar frase a frase

A técnica que o exemplo já aplica: não esperar a resposta inteira. O divisor de frases solta cada frase assim que ela termina, e a síntese da próxima acontece enquanto a atual toca:

```csharp
var fila = Channel.CreateBounded<(string Frase, byte[] Audio)>(2);
// produtor: frases do modelo -> texto para fala -> síntese -> fila
// consumidor: fila -> toca o áudio
```

O divisor precisa de cuidado com o português escrito: "R$ 19,90.", "Sr. Silva" e "1.000 pontos" não são fins de frase. E precisa esperar o caractere seguinte ao ponto, porque "19." pode virar "19,90" no próximo pedaço que o modelo gerar.

No teste com componentes de tempo controlado, o primeiro áudio sai em cerca de 300 ms, enquanto a geração inteira levaria mais de 600 ms.

## Interrupção

Ao telefone, as pessoas interrompem ("não, não é isso"). Quando a pessoa volta a falar, o agente precisa parar de falar na hora e cancelar o que ainda ia gerar e sintetizar. No exemplo, um `CancellationToken` atravessa as três etapas, e o turno registra que foi interrompido e o que chegou a ser falado. Isso importa para o histórico: o modelo deve saber que a pessoa não ouviu o resto da resposta.

## Números: o problema central de uma URA

### Da fala para o texto

| A pessoa diz | O reconhecimento devolve | O agente precisa |
|---|---|---|
| "pedido um zero zero um" | "pedido 1.001" (Whisper, no teste real) | 1001 |
| "nove nove meia sete" | "nove nove meia sete" | 9967: no Brasil, "meia" é 6 ao ditar números |
| ruído de fundo | "[MÚSICA DE FUNDO]" | nada |

A normalização junta separadores de milhar, converte sequências de dígitos falados, descarta anotações entre colchetes e mantém "um produto" como "um produto" (só sequências de dois ou mais dígitos viram número).

### Do texto para a fala

| O modelo escreve | Sem normalizar | O sintetizador recebe |
|---|---|---|
| R$ 19,90 | "erre cifrão dezenove vírgula noventa" | "dezenove reais e noventa centavos" |
| 10x sem juros | "dez xis" | "dez vezes sem juros" |
| 5% de desconto | "cinco porcento" ou pior | "cinco por cento de desconto" |
| pedido 1001 | "mil e um" | "pedido número um, zero, zero, um" |

O prompt do agente também ajuda: o `CerebroClaude` pede no máximo duas frases curtas, sem listas, emojis, links nem markdown, porque nada disso se fala.

## Teclado: o fallback que sempre funciona

Depois de duas tentativas de voz que não produzem um código válido, a URA pede para digitar ("seguido de jogo da velha"). O teclado (DTMF) não erra o que foi digitado. O teste cobre os três caminhos: voz na primeira tentativa, voz na segunda ("é o um zero zero meia" vira 1006) e teclado na terceira.

## O que só apareceu com áudio de verdade

Os testes com componentes falsos passavam. Os testes com Whisper e Piper de verdade encontraram três problemas:

| Problema | Correção |
|---|---|
| O Whisper escreveu o código como "1.001", e o agente respondeu "não entendi" | Juntar separadores de milhar antes de procurar o código |
| Sobre três segundos de ruído, o Whisper "ouviu" "[MÚSICA DE FUNDO]" **com confiança de 0,92** | Descartar anotações; validar o código (4 dígitos) em vez de confiar na confiança |
| Na ida e volta, "pedido um, zero, zero, um" falado pelo Piper voltou como "pedidum 0 0 1" | Anunciar o código com "número" e juntar dígitos soltos em sequência |

O segundo caso é um exemplo pequeno de um problema documentado: Koenecke e colegas encontraram frases inteiras inventadas pelo Whisper em cerca de 1% das transcrições analisadas, com mais ocorrências em falas com pausas longas, e 38% dessas alucinações traziam danos explícitos.

> **Confiança não é validação**
>
> Uma confiança de 0,92 sobre ruído mostra que o número que o reconhecedor devolve não diz se a transcrição está certa. Para o que importa (número de pedido, CPF, valor), valide o formato, confirme com a pessoa ("o pedido é um, zero, zero, um, certo?") e tenha o teclado como alternativa.
{: .warning }

## Verificação de conhecimento

<p class="pergunta">1. O modelo responde em 400 ms, a síntese leva 300 ms e o reconhecimento 1,6 s. Onde atacar primeiro para chegar perto de 1 segundo?</p>
<details markdown="1"><summary>Ver resposta</summary>
No reconhecimento, que sozinho já estoura a meta: reconhecimento em streaming (transcrevendo enquanto a pessoa fala, para restar pouco no fim da fala), GPU ou um serviço especializado. Melhorar só o modelo de linguagem muda pouco o total, porque o orçamento é a soma das etapas.
</details>

<p class="pergunta">2. Por que o divisor de frases não pode soltar "Seu pedido custa R$ 19." assim que vê o ponto?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque o próximo pedaço gerado pode ser ",90", e o ponto era parte de um número em formação (ou, em outros casos, de uma abreviação como "Sr."). O divisor espera o caractere seguinte: só é fim de frase se vier um espaço depois do ponto.
</details>

<p class="pergunta">3. O reconhecedor devolveu "pedido 2.001" com confiança 0,95. O agente deve consultar o pedido 2001 direto?</p>
<details markdown="1"><summary>Ver resposta</summary>
Deve confirmar antes ("o pedido é dois, zero, zero, um, certo?"), principalmente se a próxima ação muda algo. A confiança alta não garante a transcrição, como mostrou o ruído transcrito com 0,92. E a autorização no código continua garantindo que um número errado nunca mostre o pedido de outra pessoa.
</details>

## Resumo

- Arquitetura em cascata: reconhecimento, agente e síntese; o que conta é o tempo até o primeiro áudio.
- Falar frase a frase, sintetizando a próxima enquanto a atual toca, sem quebrar em "R$ 19,90" nem "Sr.".
- Interrupção cancela tudo e fica registrada.
- Números são o problema central: normalizar nos dois sentidos, ler códigos dígito a dígito, e ter o teclado como alternativa.
- Teste com áudio de verdade: os três problemas mais importantes só apareceram assim.

## Referências

- Stivers, T. et al. [Universals and cultural variation in turn-taking in conversation](https://www.pnas.org/doi/10.1073/pnas.0903616106). PNAS, 2009.
- Twilio. [A Guide to Core Latency in AI Voice Agents](https://www.twilio.com/en-us/blog/developers/best-practices/guide-core-latency-ai-voice-agents), 2025.
- Koenecke, A. et al. [Careless Whisper: Speech-to-Text Hallucination Harms](https://arxiv.org/abs/2402.08021). ACM FAccT, 2024.
- [Whisper.net](https://github.com/sandrohanea/whisper.net) e [Piper](https://github.com/OHF-Voice/piper1-gpl).
- Código: [exemplo 12](https://github.com/ejunior01/fde-lab/tree/main/12-agente-voz).
