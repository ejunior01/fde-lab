using System.Text;
using System.Text.Json.Nodes;

namespace AgenteLoja;

/// <summary>Tokens de uma chamada (ou de uma soma de chamadas), como a API devolve em <c>usage</c>.</summary>
public record Uso(long Entrada, long GravacaoCache, long LeituraCache, long Saida)
{
    public static readonly Uso Zero = new(0, 0, 0, 0);
    public long TotalEntrada => Entrada + GravacaoCache + LeituraCache;
    public long Total => TotalEntrada + Saida;
    public static Uso operator +(Uso a, Uso b) =>
        new(a.Entrada + b.Entrada, a.GravacaoCache + b.GravacaoCache, a.LeituraCache + b.LeituraCache, a.Saida + b.Saida);
}

/// <summary>HTTP puro para a Messages API, para você ver exatamente o que trafega.</summary>
/// <param name="handler">Opcional. Os testes passam uma API falsa aqui, sem rede e sem chave.</param>
public class ClaudeClient(string chave, string modelo, string urlBase, HttpMessageHandler? handler = null)
{
    const int MaxTentativas = 4;
    readonly HttpClient _http = new(handler ?? new HttpClientHandler()) { Timeout = TimeSpan.FromMinutes(2) };

    public Uso UsoTotal { get; private set; } = Uso.Zero;
    // Com cache, input_tokens é só a parte sem cache: a entrada real soma os três campos.
    public long TokensEntrada => UsoTotal.TotalEntrada;
    public long TokensSaida => UsoTotal.Saida;

    public async Task<(JsonObject Json, Uso Uso)> EnviarAsync(string sistema, JsonArray mensagens, JsonArray ferramentas)
    {
        // A API é stateless: o histórico inteiro vai em toda chamada.
        string corpo = new JsonObject
        {
            ["model"] = modelo,
            ["max_tokens"] = 4096,
            ["system"] = sistema,
            ["messages"] = mensagens.DeepClone(),
            ["tools"] = ferramentas.DeepClone(),
        }.ToJsonString();

        for (int tentativa = 1; ; tentativa++)
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, $"{urlBase.TrimEnd('/')}/v1/messages");
            req.Headers.Add("x-api-key", chave);
            req.Headers.Add("anthropic-version", "2023-06-01");
            req.Content = new StringContent(corpo, Encoding.UTF8, "application/json");

            using var resp = await _http.SendAsync(req);
            string texto = await resp.Content.ReadAsStringAsync();

            if (resp.IsSuccessStatusCode)
            {
                var json = JsonNode.Parse(texto)!.AsObject();
                var u = json["usage"];
                var uso = new Uso(
                    (long?)u?["input_tokens"] ?? 0,
                    (long?)u?["cache_creation_input_tokens"] ?? 0,
                    (long?)u?["cache_read_input_tokens"] ?? 0,
                    (long?)u?["output_tokens"] ?? 0);
                UsoTotal += uso;
                return (json, uso);
            }

            // 429 (limite) e 5xx (sobrecarga) são temporários. Outro 4xx é erro nosso: repetir não resolve.
            int status = (int)resp.StatusCode;
            if ((status != 429 && status < 500) || tentativa == MaxTentativas)
                throw new HttpRequestException($"HTTP {status}: {texto}");

            var espera = resp.Headers.RetryAfter?.Delta
                         ?? TimeSpan.FromSeconds(Math.Pow(2, tentativa - 1) + Random.Shared.NextDouble());
            await Task.Delay(espera);
        }
    }
}
