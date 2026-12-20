using System.Text.Json.Nodes;
using static AgenteLoja.Falsos;

namespace AgenteLoja;

/// <summary>Critérios de aceite de specs/002-limite-de-voltas-configuravel, contra uma API falsa.</summary>
public static class TestesVoltas
{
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
        JsonObject Busca(int tokens = 10) => PedeFerramenta("buscar_politicas", new JsonObject { ["consulta"] = "prazo de troca" }, new(tokens, 0, 0, 1));
        var pouco = new Uso(10, 0, 0, 1);

        // CA1 e CA4: o modelo nunca para de pedir ferramenta.
        await Caso("CA1", async () =>
        {
            var api = new ApiFalsa(Busca(), Busca(), Busca(), Busca(), Busca());
            var log = new List<string>();
            var r = await new Agente(Cliente(api), NovasFerramentas(), log: log.Add, maxVoltas: 3).ResponderAsync("prazo?");
            Checar("CA1 exatamente 3 chamadas com limite 3", api.Chamadas == 3, $"{api.Chamadas} chamadas");
            Checar("CA1 resposta de transferência", r.Texto.Contains("atendente humano"), r.Texto);
            Checar("CA4 log registra as voltas e as ferramentas",
                log.Any(l => l.StartsWith("[limite] 3 voltas") && l.Contains("buscar_politicas")), string.Join(" | ", log));
        });

        // CA2: resposta final na última volta permitida.
        await Caso("CA2", async () =>
        {
            var api = new ApiFalsa(Busca(), Busca(), Texto("Você tem 7 dias. [trocas.md]", pouco));
            var r = await new Agente(Cliente(api), NovasFerramentas(), maxVoltas: 3).ResponderAsync("prazo?");
            Checar("CA2 resposta na 3ª volta é a do modelo", r.Texto.StartsWith("Você tem 7 dias") && api.Chamadas == 3, r.Texto);
        });

        // CA3: leitura da configuração.
        var avisos = new List<string>();
        bool padrao = new[] { null, "", "  " }.All(v => Configuracao.LerMaxVoltas(v, avisos.Add) == 8) && avisos.Count == 0;
        bool invalidos = new[] { "abc", "0", "21", "-1", "2.5" }.All(v => Configuracao.LerMaxVoltas(v, avisos.Add) == 8) && avisos.Count == 5;
        bool validos = Configuracao.LerMaxVoltas("1") == 1 && Configuracao.LerMaxVoltas(" 5 ") == 5 && Configuracao.LerMaxVoltas("20") == 20;
        Checar("CA3 ausente dá 8 sem aviso", padrao);
        Checar("CA3 inválido dá 8 com aviso", invalidos, string.Join(" | ", avisos));
        Checar("CA3 1, 5 e 20 aceitos", validos);

        // CA5: orçamento e limite juntos; o orçamento estoura primeiro.
        await Caso("CA5", async () =>
        {
            var api = new ApiFalsa(Busca(tokens: 300), Busca(tokens: 300), Busca(), Busca());
            var log = new List<string>();
            var r = await new Agente(Cliente(api), NovasFerramentas(), log: log.Add, orcamento: 500, maxVoltas: 4).ResponderAsync("prazo?");
            Checar("CA5 o orçamento encerra antes do limite de voltas",
                api.Chamadas == 2 && r.Texto == Agente.MensagemOrcamento && !log.Any(l => l.StartsWith("[limite]")),
                $"{api.Chamadas} chamadas; {r.Texto}");
        });

        Console.WriteLine(falhas == 0 ? "Voltas: tudo certo." : $"Voltas: {falhas} falha(s).");
        return falhas == 0;
    }
}
