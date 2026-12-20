using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace AgenteLoja;

/// <summary>Critérios de aceite de specs/001-orcamento-de-tokens, contra uma API falsa.</summary>
public static class TestesOrcamento
{
    /// <summary>R6: ausente, vazio, não numérico ou menor ou igual a zero = sem orçamento.</summary>
    public static long? LerOrcamento(string? valor) =>
        long.TryParse(valor, out long n) && n > 0 ? n : null;

    public static async Task<bool> RodarAsync(BuscaBm25 busca)
    {
        int falhas = 0;
        void Checar(string nome, bool ok, string detalhe = "")
        {
            Console.WriteLine($"{(ok ? "OK  " : "FALHA")} {nome}{(ok || detalhe == "" ? "" : " -> " + detalhe)}");
            if (!ok) falhas++;
        }
        async Task Caso(string nome, Func<Task> corpo)
        {
            try { await corpo(); }
            catch (Exception e) { Checar($"{nome} terminou sem exceção", false, e.Message); }
        }
        Ferramentas NovasFerramentas() => new(busca, "C-01", confirmar: _ => false);

        // CA1: soma exata dos quatro campos.
        await Caso("CA1", async () =>
        {
            var api = new ApiFalsa(Texto("oi", new(100, 20, 30, 10)), Texto("ok", new(5, 0, 400, 7)));
            var agente = new Agente(Cliente(api), NovasFerramentas());
            await agente.ResponderAsync("primeira");
            await agente.ResponderAsync("segunda");
            Checar("CA1 soma os quatro campos de uso", agente.UsoDaConversa == new Uso(105, 20, 430, 17)
                && agente.UsoPorChamada.Count == 2, agente.UsoDaConversa.ToString());
        });

        // CA2: orçamento de 300, chamadas de 200: a segunda pergunta não chama a API.
        await Caso("CA2", async () =>
        {
            var api = new ApiFalsa(Texto("oi", new(150, 0, 0, 50)), Texto("nunca", new(150, 0, 0, 50)));
            var agente = new Agente(Cliente(api), NovasFerramentas(), orcamento: 300);
            await agente.ResponderAsync("primeira");
            await agente.ResponderAsync("segunda");
            var r = await agente.ResponderAsync("terceira");
            Checar("CA2 para de chamar a API ao atingir o orçamento", api.Chamadas == 2, $"{api.Chamadas} chamadas");
            Checar("CA2 resposta de transferência", r.Texto.Contains("atendente humano"), r.Texto);
        });

        // CA3: sem orçamento, três perguntas = três chamadas.
        await Caso("CA3", async () =>
        {
            var api = new ApiFalsa(Texto("a", new(1000, 0, 0, 1000)), Texto("b", new(1000, 0, 0, 1000)), Texto("c", new(1000, 0, 0, 1000)));
            var agente = new Agente(Cliente(api), NovasFerramentas());
            foreach (var p in new[] { "1", "2", "3" }) await agente.ResponderAsync(p);
            Checar("CA3 sem orçamento não limita", api.Chamadas == 3, $"{api.Chamadas} chamadas");
        });

        // CA4: orçamento atingido no meio de um loop de ferramentas.
        await Caso("CA4", async () =>
        {
            var api = new ApiFalsa(PedeFerramenta("buscar_politicas", new JsonObject { ["consulta"] = "prazo de troca" }, new(400, 0, 0, 100)),
                                   Texto("nunca", new(1, 0, 0, 1)));
            var agente = new Agente(Cliente(api), NovasFerramentas(), orcamento: 500);
            var r = await agente.ResponderAsync("qual o prazo de troca?");
            Checar("CA4 a ferramenta pedida roda", r.FerramentasUsadas.SequenceEqual(["buscar_politicas"]), string.Join(",", r.FerramentasUsadas));
            Checar("CA4 não há segunda chamada", api.Chamadas == 1, $"{api.Chamadas} chamadas");
            Checar("CA4 resposta de transferência", r.Texto == Agente.MensagemOrcamento, r.Texto);
        });

        // CA5: valores inválidos de LOJA_ORCAMENTO_TOKENS.
        Checar("CA5 valores inválidos = sem orçamento",
            new[] { null, "", "  ", "abc", "0", "-5", "1e3" }.All(v => LerOrcamento(v) is null) && LerOrcamento("50000") == 50000);

        Console.WriteLine(falhas == 0 ? "Orçamento: tudo certo." : $"Orçamento: {falhas} falha(s).");
        return falhas == 0;
    }

    static ClaudeClient Cliente(ApiFalsa api) => new("chave-falsa", "modelo-falso", "http://api.falsa", api);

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

    static JsonObject Texto(string texto, Uso u) => ComUso(new JsonObject
    {
        ["stop_reason"] = "end_turn",
        ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = texto }),
    }, u);

    static JsonObject PedeFerramenta(string nome, JsonObject entrada, Uso u) => ComUso(new JsonObject
    {
        ["stop_reason"] = "tool_use",
        ["content"] = new JsonArray(new JsonObject { ["type"] = "tool_use", ["id"] = "toolu_1", ["name"] = nome, ["input"] = entrada }),
    }, u);

    /// <summary>Devolve as respostas na ordem e conta as chamadas.</summary>
    sealed class ApiFalsa(params JsonObject[] respostas) : HttpMessageHandler
    {
        readonly Queue<JsonObject> _fila = new(respostas);
        public int Chamadas { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            Chamadas++;
            var corpo = _fila.Count > 0 ? _fila.Dequeue().ToJsonString() : """{"error":"sem resposta"}""";
            var status = corpo.Contains("\"error\"") ? HttpStatusCode.BadRequest : HttpStatusCode.OK;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(corpo, Encoding.UTF8, "application/json") });
        }
    }
}
