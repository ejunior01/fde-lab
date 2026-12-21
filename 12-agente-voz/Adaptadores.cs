using System.Diagnostics;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Whisper.net;

namespace AgenteVoz;

/// <summary>Baixa um arquivo de modelo uma vez e só o aceita se o SHA-256 conferir.</summary>
public static class Modelos
{
    public static string Pasta => Environment.GetEnvironmentVariable("VOZ_MODELOS")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache", "fde-lab", "voz");

    public static async Task<string> GarantirAsync(string url, string nome, string sha256, Action<string>? log = null)
    {
        Directory.CreateDirectory(Pasta);
        string caminho = Path.Combine(Pasta, nome);
        if (File.Exists(caminho) && await HashAsync(caminho) == sha256) return caminho;
        log?.Invoke($"Baixando {nome}...");
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        string tmp = caminho + ".parcial";
        await using (var d = File.Create(tmp))
        await using (var o = await http.GetStreamAsync(url)) await o.CopyToAsync(d);
        if (await HashAsync(tmp) is var h && h != sha256)
        {
            File.Delete(tmp);
            throw new InvalidOperationException($"SHA-256 de {nome} não confere: {h}");
        }
        File.Move(tmp, caminho, overwrite: true);
        return caminho;
    }

    static async Task<string> HashAsync(string c) { await using var f = File.OpenRead(c); return Convert.ToHexStringLower(await SHA256.HashDataAsync(f)); }

    public static Task<string> WhisperBaseAsync(Action<string>? log = null) => GarantirAsync(
        "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-base.bin", "ggml-base.bin",
        "60ed5bc3dd14eea856493d334349b405782ddcaf0028d4b5df4088345fba2efe", log);

    public static async Task<string> VozPiperAsync(Action<string>? log = null)
    {
        const string b = "https://huggingface.co/rhasspy/piper-voices/resolve/main/pt/pt_BR/faber/medium/";
        await GarantirAsync(b + "pt_BR-faber-medium.onnx.json", "pt_BR-faber-medium.onnx.json",
            "6b6801319e5a70aa4d75c63343515f55d1cd671ecd1ac511586bc16216812261", log);
        return await GarantirAsync(b + "pt_BR-faber-medium.onnx", "pt_BR-faber-medium.onnx",
            "75e913eb463db0b6ac7ddf68d3e4c9ac19ace36dc3b710a81039b448352b8ffc", log);
    }
}

/// <summary>Whisper rodando na máquina (whisper.cpp via Whisper.net).</summary>
public sealed class TranscritorWhisper(string modelo) : ITranscritor, IDisposable
{
    readonly WhisperFactory _fabrica = WhisperFactory.FromPath(modelo);

    public async Task<Transcricao> TranscreverAsync(Stream wav, CancellationToken ct)
    {
        // Um processador por chamada: o do Whisper.net não pode ser usado por duas transcrições ao mesmo tempo.
        await using var proc = _fabrica.CreateBuilder().WithLanguage("pt").WithProbabilities().Build();
        var texto = new StringBuilder();
        var probs = new List<float>();
        await foreach (var s in proc.ProcessAsync(wav, ct))
        {
            texto.Append(s.Text);
            probs.Add(s.Probability);
        }
        return new(texto.ToString().Trim(), probs.Count == 0 ? 0 : probs.Average());
    }

    public void Dispose() => _fabrica.Dispose();
}

/// <summary>Piper (voz neural local) chamado como processo. Devolve WAV.</summary>
public sealed class SintetizadorPiper(string voz, string python = "python3") : ISintetizador
{
    public async Task<byte[]> SintetizarAsync(string frase, CancellationToken ct)
    {
        var psi = new ProcessStartInfo(python, ["-m", "piper", "-m", voz, "-f", "-"])
        {
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
        };
        using var p = Process.Start(psi) ?? throw new InvalidOperationException("Não consegui iniciar o Piper.");
        await p.StandardInput.WriteAsync(frase);
        p.StandardInput.Close();
        using var ms = new MemoryStream();
        var erro = p.StandardError.ReadToEndAsync(ct);
        await p.StandardOutput.BaseStream.CopyToAsync(ms, ct);
        await p.WaitForExitAsync(ct);
        if (p.ExitCode != 0) throw new InvalidOperationException($"Piper falhou: {await erro}");
        return ms.ToArray();
    }
}

/// <summary>Grava cada frase num WAV numerado. Numa chamada real, isto seria o canal de áudio da telefonia.</summary>
public sealed class SaidaArquivos(string pasta) : ISaidaAudio
{
    int _n;
    public async Task TocarAsync(byte[] audio, CancellationToken ct)
    {
        Directory.CreateDirectory(pasta);
        await File.WriteAllBytesAsync(Path.Combine(pasta, $"resposta-{Interlocked.Increment(ref _n):00}.wav"), audio, ct);
    }
}

/// <summary>Um cérebro de demonstração, determinístico, que responde em pedaços como um modelo faria.</summary>
public sealed class CerebroLoja(TimeSpan? atrasoPorPedaco = null) : ICerebro
{
    static readonly Dictionary<string, string> Pedidos = new() { ["1001"] = "em transporte", ["1002"] = "entregue" };

    public async IAsyncEnumerable<string> ResponderAsync(string pergunta, [EnumeratorCancellation] CancellationToken ct)
    {
        string resposta = System.Text.RegularExpressions.Regex.Match(pergunta, @"\b\d{4}\b") is { Success: true } m
            ? Pedidos.TryGetValue(m.Value, out var s) ? $"Encontrei o pedido {m.Value}. Ele está {s}. Posso ajudar em mais alguma coisa?"
                                                      : $"Não encontrei o pedido {m.Value}. Pode confirmar o número?"
            : pergunta.Contains("devol", StringComparison.OrdinalIgnoreCase)
                ? "Você pode devolver em até 7 dias após a entrega. O frete da devolução é por conta da loja."
                : "Desculpe, não entendi. Pode repetir?";
        foreach (var palavra in resposta.Split(' '))
        {
            if (atrasoPorPedaco is { } a) await Task.Delay(a, ct);
            yield return palavra + " ";
        }
    }
}

/// <summary>Claude em streaming (Messages API, SSE), em HTTP puro, como o exemplo 03.</summary>
public sealed class CerebroClaude(string chave, string modelo, HttpMessageHandler? handler = null,
    string urlBase = "https://api.anthropic.com") : ICerebro
{
    readonly HttpClient _http = new(handler ?? new HttpClientHandler()) { Timeout = TimeSpan.FromMinutes(2) };

    const string Sistema = """
        Você é a URA da Loja Aurora. Responda em português, em no máximo duas frases curtas, porque a resposta
        será falada ao telefone. Não use listas, emojis, links nem markdown.
        """;

    public async IAsyncEnumerable<string> ResponderAsync(string pergunta, [EnumeratorCancellation] CancellationToken ct)
    {
        var corpo = new JsonObject
        {
            ["model"] = modelo, ["max_tokens"] = 300, ["stream"] = true, ["system"] = Sistema,
            ["messages"] = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = pergunta }),
        };
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{urlBase.TrimEnd('/')}/v1/messages")
        {
            Content = new StringContent(corpo.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        req.Headers.Add("x-api-key", chave);
        req.Headers.Add("anthropic-version", "2023-06-01");
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();
        using var leitor = new StreamReader(await resp.Content.ReadAsStreamAsync(ct));
        while (await leitor.ReadLineAsync(ct) is { } linha)
        {
            if (!linha.StartsWith("data:")) continue;
            JsonNode? ev = JsonNode.Parse(linha[5..].Trim());
            string? tipo = ev?["type"]?.GetValue<string>();
            JsonNode? delta = ev?["delta"];
            if (tipo == "content_block_delta" && delta?["type"]?.GetValue<string>() == "text_delta")
                yield return delta["text"]?.GetValue<string>() ?? "";
            else if (tipo == "error")
                throw new HttpRequestException("Erro no stream: " + ev?["error"]?["message"]?.GetValue<string>());
            else if (tipo == "message_stop")
                yield break;
            // ping, message_start, content_block_start/stop, message_delta e tipos novos: ignorados.
        }
    }
}
