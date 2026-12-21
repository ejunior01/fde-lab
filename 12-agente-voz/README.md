# 12 · Agente de voz

Fala → texto → agente → texto → fala, com as preocupações de uma URA: números falados, texto preparado para a fala, resposta falada frase a frase enquanto o modelo ainda gera, interrupção e fallback para o teclado (DTMF). Tudo roda na máquina: Whisper para reconhecer e Piper para falar.

## Rodar

```bash
dotnet run -- testar                       # 14 checagens com componentes falsos: sem modelos, em segundos
pip install piper-tts                      # para a síntese de voz (precisa também de ffmpeg)
dotnet run -- testar-audio                 # Whisper e Piper de verdade; baixa ~210 MB na primeira vez
dotnet run -- falar audios/pedido.wav      # um turno completo; respostas em ./saida
```

Com `ANTHROPIC_API_KEY`, o `falar` usa o Claude em streaming como cérebro; sem ela, um cérebro de demonstração. Os modelos ficam em `~/.cache/fde-lab/voz` e só são carregados se o SHA-256 conferir. Os áudios de teste são gerados por `gerar-audios.sh`.

## Arquivos

| Arquivo | Papel |
|---|---|
| `Turno.cs` | O turno: reconhecer, normalizar, gerar em streaming, dividir em frases, sintetizar a próxima enquanto a atual toca, interromper. E a coleta de código com fallback para o teclado |
| `Numeros.cs` | Números por extenso para a fala; dinheiro, porcentagem e códigos; de volta para dígitos no que a pessoa disse |
| `Frases.cs` | Solta cada frase assim que termina, sem quebrar em "R$ 19,90", "Sr." ou "1.000" |
| `Adaptadores.cs` | Whisper (Whisper.net), Piper (processo), saída em arquivo, Claude em streaming (SSE) e um cérebro de demonstração |
| `Testes.cs` | Os dois níveis de teste |

## O que os testes com áudio de verdade ensinaram

| O que aconteceu | Correção |
|---|---|
| O Whisper escreveu o código como "1.001" | A normalização junta separadores de milhar antes de procurar o código |
| Sobre três segundos de ruído, ele "ouviu" "[MÚSICA DE FUNDO]" com confiança de 0,92 | Anotações entre colchetes são descartadas; a validação do código (4 dígitos), e não a confiança, manda para o teclado |
| Falado pelo Piper, "pedido um, zero, zero, um" voltou como "pedidum 0 0 1" | Códigos são anunciados com "número", e dígitos soltos em sequência viram um código |

## Latência medida (2 CPUs, sem GPU)

| Etapa | Tempo |
|---|---|
| Reconhecimento (Whisper base, ~3 s de fala) | 1,6 a 1,8 s |
| Até o primeiro áudio | 2,4 a 2,8 s |

Numa conversa por voz, a meta usual fica abaixo de 1 segundo entre o fim da fala e o início da resposta. Para chegar lá: reconhecimento em streaming (ou GPU), modelo rápido, e a fala frase a frase que este exemplo já faz.
