using System.Text;
using System.Text.Json.Nodes;

namespace AgenteLoja;

/// <summary>HTTP puro para a Messages API, para você ver exatamente o que trafega.</summary>
public class ClaudeClient(string chave, string modelo, string urlBase)
{
    const int MaxTentativas = 4;
    readonly HttpClient _http = new() { Timeout = TimeSpan.FromMinutes(2) };

    public long TokensEntrada { get; private set; }
    public long TokensSaida { get; private set; }

    public async Task<JsonObject> EnviarAsync(string sistema, JsonArray mensagens, JsonArray ferramentas)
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
                TokensEntrada += (long?)json["usage"]?["input_tokens"] ?? 0;
                TokensSaida += (long?)json["usage"]?["output_tokens"] ?? 0;
                return json;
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
