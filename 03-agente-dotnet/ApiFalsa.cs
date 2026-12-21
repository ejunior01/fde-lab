using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace AgenteLoja;

/// <summary>Uma Messages API falsa: devolve as respostas na ordem e conta as chamadas. Sem rede, sem chave.</summary>
public sealed class ApiFalsa(params JsonObject[] respostas) : HttpMessageHandler
{
    readonly Queue<JsonObject> _fila = new(respostas);
    public int Chamadas { get; private set; }

    /// <summary>Os corpos enviados ao modelo: é aqui que se vê se um dado vazou para o contexto.</summary>
    public List<string> Enviados { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
    {
        Enviados.Add(req.Content is null ? "" : await req.Content.ReadAsStringAsync(ct));
        Chamadas++;
        var corpo = _fila.Count > 0 ? _fila.Dequeue().ToJsonString() : """{"error":"sem resposta"}""";
        var status = corpo.Contains("\"error\"") ? HttpStatusCode.BadRequest : HttpStatusCode.OK;
        return new HttpResponseMessage(status) { Content = new StringContent(corpo, Encoding.UTF8, "application/json") };
    }
}

/// <summary>Construtores de respostas da API para os testes das specs.</summary>
public static class Falsos
{
    static int _id;

    public static ClaudeClient Cliente(ApiFalsa api) => new("chave-falsa", "modelo-falso", "http://api.falsa", api);

    static JsonObject ComUso(JsonObject r, Uso u)
    {
        r["usage"] = new JsonObject
        {
            ["input_tokens"] = u.Entrada,
            ["cache_creation_input_tokens"] = u.GravacaoCache,
            ["cache_read_input_tokens"] = u.LeituraCache,
            ["output_tokens"] = u.Saida,
        };
        return r;
    }

    public static JsonObject Texto(string texto, Uso u) => ComUso(new JsonObject
    {
        ["stop_reason"] = "end_turn",
        ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = texto }),
    }, u);

    public static JsonObject PedeFerramenta(string nome, JsonObject entrada, Uso u) => ComUso(new JsonObject
    {
        ["stop_reason"] = "tool_use",
        ["content"] = new JsonArray(new JsonObject
        {
            ["type"] = "tool_use", ["id"] = $"toolu_{Interlocked.Increment(ref _id)}", ["name"] = nome, ["input"] = entrada,
        }),
    }, u);
}
