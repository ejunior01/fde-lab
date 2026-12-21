// Agente de voz: fala → texto → agente → texto → fala, com as preocupações de uma URA.
//
//   dotnet run -- testar                 normalização, frases, turno, interrupção, DTMF e SSE   (offline, sem modelos)
//   dotnet run -- testar-audio           Whisper e Piper de verdade sobre os áudios gerados      (baixa ~210 MB)
//   dotnet run -- falar <arquivo.wav>    um turno completo; com ANTHROPIC_API_KEY o cérebro é o Claude
//
// Os modelos (Whisper base e a voz pt_BR do Piper) ficam em ~/.cache/fde-lab/voz, com SHA-256 conferido.

using System.Text;
using AgenteVoz;

Console.OutputEncoding = Encoding.UTF8;
switch (args)
{
    case ["testar"]:
        return await Testes.UnidadesAsync() ? 0 : 1;
    case ["testar-audio"]:
        return await Testes.AudioAsync() ? 0 : 1;
    case ["falar", var arquivo]:
        using (var whisper = new TranscritorWhisper(await Modelos.WhisperBaseAsync(Console.Error.WriteLine)))
        {
            string? chave = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
            ICerebro cerebro = string.IsNullOrWhiteSpace(chave)
                ? new CerebroLoja()
                : new CerebroClaude(chave, Environment.GetEnvironmentVariable("CLAUDE_MODEL") ?? "claude-haiku-5-5");
            var piper = new SintetizadorPiper(await Modelos.VozPiperAsync(Console.Error.WriteLine));
            await using var entrada = File.OpenRead(arquivo);
            var m = await new Turno(whisper, cerebro, piper, new SaidaArquivos("saida")).ExecutarAsync(entrada);
            Console.WriteLine($"Ouvi: {m.Transcrito}");
            foreach (var f in m.FrasesFaladas) Console.WriteLine($"Falei: {f}");
            Console.WriteLine($"Reconhecimento {m.Reconhecimento.TotalMilliseconds:F0} ms | primeiro áudio {m.AtePrimeiroAudio.TotalMilliseconds:F0} ms | total {m.Total.TotalMilliseconds:F0} ms");
            Console.WriteLine("Áudios da resposta em ./saida");
        }
        return 0;
    default:
        Console.Error.WriteLine("Comandos: testar | testar-audio | falar <arquivo.wav>");
        return 2;
}
