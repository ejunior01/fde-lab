using System.Diagnostics;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text;

namespace AgenteVoz;

public static class Testes
{
    static int _falhas;
    static void Checar(string nome, bool ok, string detalhe = "")
    {
        Console.WriteLine($"{(ok ? "OK   " : "FALHA")} {nome}{(ok || detalhe == "" ? "" : " -> " + detalhe)}");
        if (!ok) _falhas++;
    }
    static bool Fim() { Console.WriteLine(_falhas == 0 ? "Tudo certo." : $"{_falhas} falha(s)."); return _falhas == 0; }

    // Componentes falsos, com tempos controlados.
    sealed class OuvidoFalso(params string[] textos) : ITranscritor
    {
        int _i;
        public async Task<Transcricao> TranscreverAsync(Stream wav, CancellationToken ct)
        { await Task.Delay(50, ct); return new(textos[Math.Min(_i++, textos.Length - 1)], 0.9f); }
    }
    sealed class VozFalsa : ISintetizador
    {
        public List<string> Recebido { get; } = [];
        public async Task<byte[]> SintetizarAsync(string frase, CancellationToken ct)
        { await Task.Delay(100, ct); lock (Recebido) Recebido.Add(frase); return Encoding.UTF8.GetBytes(frase); }
    }
    sealed class SaidaFalsa : ISaidaAudio
    {
        public async Task TocarAsync(byte[] audio, CancellationToken ct) => await Task.Delay(300, ct);
    }
    static async IAsyncEnumerable<string> EmPedacos(IEnumerable<string> pedacos)
    {
        foreach (var p in pedacos) { await Task.Yield(); yield return p; }
    }

    public static async Task<bool> UnidadesAsync()
    {
        Console.OutputEncoding = Encoding.UTF8;

        // Números por extenso.
        var extenso = new Dictionary<int, string>
        {
            [0] = "zero", [19] = "dezenove", [21] = "vinte e um", [100] = "cem", [101] = "cento e um",
            [1001] = "mil e um", [1200] = "mil e duzentos", [1250] = "mil duzentos e cinquenta", [2000] = "dois mil",
        };
        var erradosExtenso = extenso.Where(kv => Numeros.PorExtenso(kv.Key) != kv.Value).Select(kv => $"{kv.Key}={Numeros.PorExtenso(kv.Key)}").ToList();
        Checar("números por extenso", erradosExtenso.Count == 0, string.Join("; ", erradosExtenso));

        // Texto para a fala.
        var fala = new Dictionary<string, string>
        {
            ["O frete custa R$ 19,90."] = "O frete custa dezenove reais e noventa centavos.",
            ["Acima de R$ 199 é grátis."] = "Acima de cento e noventa e nove reais é grátis.",
            ["Custa R$ 1,00."] = "Custa um real.",
            ["Pix tem 5% de desconto."] = "Pix tem cinco por cento de desconto.",
            ["Em até 10x sem juros."] = "Em até dez vezes sem juros.",
            ["O pedido 1001 está em transporte."] = "O pedido número um, zero, zero, um está em transporte.",
            ["Você tem 7 dias."] = "Você tem sete dias.",
        };
        var erradosFala = fala.Where(kv => Numeros.ParaFala(kv.Key) != kv.Value).Select(kv => Numeros.ParaFala(kv.Key)).ToList();
        Checar("texto para a fala (dinheiro, %, vezes, códigos)", erradosFala.Count == 0, string.Join(" | ", erradosFala));

        // O que a pessoa disse, de volta para dígitos.
        var digitos = new Dictionary<string, string>
        {
            ["Quero saber do meu pedido um zero zero um."] = "Quero saber do meu pedido 1001.",
            ["Meu pedido é um, zero, zero, dois"] = "Meu pedido é 1002",
            ["Telefone nove nove meia sete"] = "Telefone 9967",
            ["Quero devolver um produto"] = "Quero devolver um produto",
            ["Quero saber do meu pedido 1.001."] = "Quero saber do meu pedido 1001.",
            ["[MÚSICA DE FUNDO]"] = "",
            ["encontrei o pedido número 1 0 0 1."] = "encontrei o pedido número 1001.",
            ["O total foi R$ 1.001,50"] = "O total foi R$ 1.001,50",
        };
        var erradosDigitos = digitos.Where(kv => Numeros.DigitosFalados(kv.Key) != kv.Value).Select(kv => Numeros.DigitosFalados(kv.Key)).ToList();
        Checar("dígitos falados e 1.001 viram número; anotações somem; 'um produto' e dinheiro ficam", erradosDigitos.Count == 0, string.Join(" | ", erradosDigitos));

        // Divisão em frases durante o streaming.
        var frases = new List<string>();
        await foreach (var f in Frases.DividirAsync(EmPedacos(["Seu pedido custa R$ 19", ",90. Ele", " chega em 5 dias. Sr.", " Silva, são 1.000 pontos", ". Obrigado!"])))
            frases.Add(f);
        Checar("frases: não quebra em R$ 19,90, Sr. nem 1.000",
            frases.SequenceEqual(["Seu pedido custa R$ 19,90.", "Ele chega em 5 dias.", "Sr. Silva, são 1.000 pontos.", "Obrigado!"]),
            string.Join(" | ", frases));

        // Turno completo com componentes falsos: o primeiro áudio sai antes de o modelo terminar de gerar.
        var voz = new VozFalsa();
        var cerebro = new CerebroLoja(TimeSpan.FromMilliseconds(40));
        var turno = new Turno(new OuvidoFalso("quero saber do pedido um zero zero um"), cerebro, voz, new SaidaFalsa());
        var m = await turno.ExecutarAsync(Stream.Null);
        int palavras = "Encontrei o pedido 1001. Ele está em transporte. Posso ajudar em mais alguma coisa?".Split(' ').Length;
        var geracaoInteira = TimeSpan.FromMilliseconds(40 * palavras);
        Checar("turno: transcrição normalizada", m.Transcrito == "quero saber do pedido 1001", m.Transcrito);
        Checar("turno: três frases faladas, na ordem", m.FrasesFaladas.Count == 3 && m.FrasesFaladas[0] == "Encontrei o pedido 1001.");
        Checar("turno: o sintetizador recebe o texto normalizado", voz.Recebido[0] == "Encontrei o pedido número um, zero, zero, um.", voz.Recebido[0]);
        Checar("turno: primeiro áudio antes do fim da geração (streaming por frase)",
            m.AtePrimeiroAudio < m.Reconhecimento + geracaoInteira,
            $"primeiro áudio {m.AtePrimeiroAudio.TotalMilliseconds:F0} ms; geração inteira {geracaoInteira.TotalMilliseconds:F0} ms");
        Console.WriteLine($"      reconhecimento {m.Reconhecimento.TotalMilliseconds:F0} ms | 1ª frase {m.AtePrimeiraFrase.TotalMilliseconds:F0} ms | " +
                          $"1º áudio {m.AtePrimeiroAudio.TotalMilliseconds:F0} ms | total {m.Total.TotalMilliseconds:F0} ms");

        // Interrupção: a pessoa volta a falar no meio da resposta.
        using var interromper = new CancellationTokenSource(TimeSpan.FromMilliseconds(700));
        var mi = await new Turno(new OuvidoFalso("pedido um zero zero um"), new CerebroLoja(TimeSpan.FromMilliseconds(40)), new VozFalsa(), new SaidaFalsa())
            .ExecutarAsync(Stream.Null, interromper.Token);
        Checar("interrupção: para de falar e marca o turno", mi.Interrompido && mi.FrasesFaladas.Count < 3, $"{mi.FrasesFaladas.Count} frases");

        // Coleta de código com fallback para o teclado.
        var coleta = new ColetaDeCodigo(new OuvidoFalso("hã, não sei", "é aquele de ontem"));
        var r = await coleta.ColetarAsync(teclado => Task.FromResult<ColetaDeCodigo.Entrada>(
            teclado ? new ColetaDeCodigo.Teclas("1001#") : new ColetaDeCodigo.Fala(Stream.Null)));
        Checar("DTMF: depois de duas falhas de voz, pede teclado e aceita 1001#",
            r.Codigo == "1001" && r.Origem == "teclado" && r.Tentativas == 3 && r.Avisos.Last().Contains("Digite"), $"{r.Codigo} {r.Origem} {r.Tentativas}");
        var rv = await new ColetaDeCodigo(new OuvidoFalso("não lembro", "é o um zero zero meia")).ColetarAsync(
            _ => Task.FromResult<ColetaDeCodigo.Entrada>(new ColetaDeCodigo.Fala(Stream.Null)));
        Checar("voz: 'um zero zero meia' na segunda tentativa vira 1006", rv.Codigo == "1006" && rv.Origem == "voz" && rv.Tentativas == 2);

        // Streaming do Claude (SSE), contra uma API falsa.
        string sse = """
            event: message_start
            data: {"type":"message_start","message":{"id":"m1","content":[]}}

            event: ping
            data: {"type":"ping"}

            event: content_block_delta
            data: {"type":"content_block_delta","index":0,"delta":{"type":"text_delta","text":"Seu pedido "}}

            event: evento_novo
            data: {"type":"evento_novo","qualquer":"coisa"}

            event: content_block_delta
            data: {"type":"content_block_delta","index":0,"delta":{"type":"text_delta","text":"está em transporte."}}

            event: message_stop
            data: {"type":"message_stop"}

            """;
        var claude = new CerebroClaude("chave-falsa", "modelo", new ApiSse(sse), "http://api.falsa");
        var texto = new StringBuilder();
        await foreach (var p in claude.ResponderAsync("pedido 1001", default)) texto.Append(p);
        Checar("SSE: junta os deltas e ignora ping e eventos desconhecidos", texto.ToString() == "Seu pedido está em transporte.", texto.ToString());

        bool erro = false;
        try
        {
            await foreach (var _ in new CerebroClaude("k", "m", new ApiSse("data: {\"type\":\"error\",\"error\":{\"type\":\"overloaded_error\",\"message\":\"Overloaded\"}}\n\n"), "http://x")
                .ResponderAsync("oi", default)) { }
        }
        catch (HttpRequestException e) { erro = e.Message.Contains("Overloaded"); }
        Checar("SSE: evento de erro no meio do stream vira exceção", erro);

        return Fim();
    }

    sealed class ApiSse(string corpo) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(corpo, Encoding.UTF8, "text/event-stream") });
    }

    /// <summary>Integração com modelos de verdade: Whisper (e Piper, se instalado) sobre os áudios gerados.</summary>
    public static async Task<bool> AudioAsync()
    {
        Console.OutputEncoding = Encoding.UTF8;
        string audios = Path.Combine(AppContext.BaseDirectory, "audios");
        using var whisper = new TranscritorWhisper(await Modelos.WhisperBaseAsync(Console.Error.WriteLine));

        async Task<Transcricao> Ouvir(string arquivo, ITranscritor? t = null)
        { await using var f = File.OpenRead(Path.Combine(audios, arquivo)); return await (t ?? whisper).TranscreverAsync(f, default); }

        var sw = Stopwatch.StartNew();
        var pedido = await Ouvir("pedido.wav");
        Console.WriteLine($"      pedido.wav: \"{pedido.Texto}\" ({sw.ElapsedMilliseconds} ms, confiança {pedido.Confianca:F2})");
        Checar("Whisper: 'pedido um zero zero um' vira 1001", Numeros.DigitosFalados(pedido.Texto).Contains("1001"), pedido.Texto);

        var devolucao = await Ouvir("devolucao.wav");
        Console.WriteLine($"      devolucao.wav: \"{devolucao.Texto}\"");
        Checar("Whisper: pergunta de devolução", devolucao.Texto.Contains("devolver", StringComparison.OrdinalIgnoreCase), devolucao.Texto);

        var ruido = await Ouvir("ruido.wav");
        Console.WriteLine($"      ruido.wav: \"{ruido.Texto}\" (confiança {ruido.Confianca:F2})");
        var coleta = await new ColetaDeCodigo(whisper).ColetarAsync(async teclado => teclado
            ? new ColetaDeCodigo.Teclas("1001#")
            : new ColetaDeCodigo.Fala(new MemoryStream(await File.ReadAllBytesAsync(Path.Combine(audios, "ruido.wav")))));
        Checar("ruído não vira código: cai no teclado", coleta.Origem == "teclado" && coleta.Codigo == "1001", $"{coleta.Origem} {coleta.Codigo}");

        // Turno completo, com voz de verdade, se o Piper estiver instalado.
        if (!await PiperDisponivelAsync())
        {
            Console.WriteLine("      (Piper não encontrado: pip install piper-tts. Pulando a síntese.)");
            return Fim();
        }
        string pasta = Path.Combine(Path.GetTempPath(), "voz-" + Guid.NewGuid().ToString("N")[..6]);
        var piper = new SintetizadorPiper(await Modelos.VozPiperAsync(Console.Error.WriteLine));
        await using var entrada = File.OpenRead(Path.Combine(audios, "pedido.wav"));
        var m = await new Turno(whisper, new CerebroLoja(), piper, new SaidaArquivos(pasta)).ExecutarAsync(entrada);
        var gerados = Directory.GetFiles(pasta, "*.wav").Order().ToList();
        Checar("turno real: três frases sintetizadas em WAV", gerados.Count == 3 && gerados.All(g => new FileInfo(g).Length > 10_000), gerados.Count.ToString());
        Console.WriteLine($"      reconhecimento {m.Reconhecimento.TotalMilliseconds:F0} ms | 1º áudio {m.AtePrimeiroAudio.TotalMilliseconds:F0} ms | total {m.Total.TotalMilliseconds:F0} ms");

        // Ida e volta: o Whisper ouve a primeira frase que o Piper falou.
        string wav16 = Path.Combine(pasta, "r16.wav");
        var ffmpeg = Process.Start("ffmpeg", ["-loglevel", "error", "-y", "-i", gerados[0], "-ar", "16000", "-ac", "1", "-c:a", "pcm_s16le", wav16])!;
        await ffmpeg.WaitForExitAsync();
        await using (var f = File.OpenRead(wav16))
        {
            var volta = await whisper.TranscreverAsync(f, default);
            Console.WriteLine($"      ida e volta: \"{volta.Texto}\"");
            Checar("ida e volta: a fala sintetizada é entendida, com o código", Numeros.DigitosFalados(volta.Texto).Contains("1001"), volta.Texto);
        }
        Directory.Delete(pasta, true);
        return Fim();
    }

    static async Task<bool> PiperDisponivelAsync()
    {
        try
        {
            var p = Process.Start(new ProcessStartInfo("python3", ["-m", "piper", "--help"]) { RedirectStandardOutput = true, RedirectStandardError = true })!;
            await p.WaitForExitAsync();
            return p.ExitCode == 0;
        }
        catch { return false; }
    }
}
