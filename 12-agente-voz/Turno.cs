using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace AgenteVoz;

public record Transcricao(string Texto, float Confianca);

/// <summary>Fala para texto (Whisper local, Azure Speech, Deepgram...).</summary>
public interface ITranscritor { Task<Transcricao> TranscreverAsync(Stream wav16kMono, CancellationToken ct); }

/// <summary>O agente, devolvendo a resposta em pedaços (streaming).</summary>
public interface ICerebro { IAsyncEnumerable<string> ResponderAsync(string pergunta, CancellationToken ct); }

/// <summary>Texto para fala (Piper local, Azure, ElevenLabs...).</summary>
public interface ISintetizador { Task<byte[]> SintetizarAsync(string frase, CancellationToken ct); }

/// <summary>Onde o áudio toca: a chamada telefônica, o alto-falante, um arquivo.</summary>
public interface ISaidaAudio { Task TocarAsync(byte[] audio, CancellationToken ct); }

public record Metricas(
    string Transcrito, TimeSpan Reconhecimento, TimeSpan AtePrimeiraFrase, TimeSpan AtePrimeiroAudio, TimeSpan Total,
    IReadOnlyList<string> FrasesFaladas, bool Interrompido);

/// <summary>
/// Um turno: ouvir, entender, responder falando. As frases são sintetizadas enquanto a anterior toca, e uma
/// interrupção (a pessoa voltou a falar) cancela o que falta.
/// </summary>
public class Turno(ITranscritor ouvido, ICerebro cerebro, ISintetizador voz, ISaidaAudio saida)
{
    public async Task<Metricas> ExecutarAsync(Stream audio, CancellationToken interrupcao = default)
    {
        var relogio = Stopwatch.StartNew();
        var t = await ouvido.TranscreverAsync(audio, interrupcao);
        string pergunta = Numeros.DigitosFalados(t.Texto);
        var reconhecimento = relogio.Elapsed;

        TimeSpan primeiraFrase = TimeSpan.Zero, primeiroAudio = TimeSpan.Zero;
        var faladas = new List<string>();
        bool interrompido = false;

        // Duas etapas ligadas por um canal pequeno: enquanto uma frase toca, a próxima já está sendo sintetizada.
        var fila = Channel.CreateBounded<(string Frase, byte[] Audio)>(2);
        var producao = Task.Run(async () =>
        {
            try
            {
                await foreach (var frase in Frases.DividirAsync(cerebro.ResponderAsync(pergunta, interrupcao)).WithCancellation(interrupcao))
                {
                    if (primeiraFrase == TimeSpan.Zero) primeiraFrase = relogio.Elapsed;
                    byte[] a = await voz.SintetizarAsync(Numeros.ParaFala(frase), interrupcao);
                    await fila.Writer.WriteAsync((frase, a), interrupcao);
                }
                fila.Writer.Complete();
            }
            catch (Exception e) { fila.Writer.Complete(e); }
        });

        try
        {
            await foreach (var (frase, a) in fila.Reader.ReadAllAsync(interrupcao))
            {
                if (primeiroAudio == TimeSpan.Zero) primeiroAudio = relogio.Elapsed;
                await saida.TocarAsync(a, interrupcao);
                faladas.Add(frase);
            }
            await producao;
        }
        catch (OperationCanceledException) when (interrupcao.IsCancellationRequested)
        {
            interrompido = true;
        }
        return new(pergunta, reconhecimento, primeiraFrase, primeiroAudio, relogio.Elapsed, faladas, interrompido);
    }
}

/// <summary>
/// Coleta de um código (número do pedido) com fallback para o teclado: depois de duas tentativas de voz
/// que não deram um código válido, a URA pede para digitar. Teclado nunca erra o que foi digitado.
/// </summary>
public class ColetaDeCodigo(ITranscritor ouvido, int digitos = 4, int tentativasDeVoz = 2)
{
    public abstract record Entrada;
    public sealed record Fala(Stream Audio) : Entrada;
    public sealed record Teclas(string Dtmf) : Entrada;

    public record Resultado(string? Codigo, string Origem, int Tentativas, IReadOnlyList<string> Avisos);

    /// <param name="proxima">Pede a próxima entrada; o bool diz se a URA está pedindo teclado.</param>
    public async Task<Resultado> ColetarAsync(Func<bool, Task<Entrada>> proxima, CancellationToken ct = default)
    {
        var avisos = new List<string>();
        for (int tentativa = 1; tentativa <= tentativasDeVoz + 1; tentativa++)
        {
            bool teclado = tentativa > tentativasDeVoz;
            if (teclado) avisos.Add($"Digite o número do pedido, com {digitos} dígitos, seguido de jogo da velha.");
            var entrada = await proxima(teclado);
            string? codigo = entrada switch
            {
                Teclas k when k.Dtmf.TrimEnd('#') is var d && d.Length == digitos && d.All(char.IsAsciiDigit) => d,
                Fala f => System.Text.RegularExpressions.Regex.Match(
                    Numeros.DigitosFalados((await ouvido.TranscreverAsync(f.Audio, ct)).Texto), $@"\b\d{{{digitos}}}\b").Value is { Length: > 0 } v ? v : null,
                _ => null,
            };
            if (codigo is not null) return new(codigo, entrada is Teclas ? "teclado" : "voz", tentativa, avisos);
            if (!teclado) avisos.Add("Não entendi o número. Pode repetir, dígito por dígito?");
        }
        return new(null, "nenhuma", tentativasDeVoz + 1, avisos);
    }
}
