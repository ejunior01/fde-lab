using System.Text.Json;

namespace AgenteLoja;

/// <summary>
/// Evals: o "teste unitário" de um sistema que varia. A saída não é comparada com um texto fixo,
/// e sim com critérios: qual ferramenta usou, o que a resposta precisa e não pode conter.
/// </summary>
public static class Avaliacao
{
    // Em Contem, "a|b" aceita qualquer uma das alternativas.
    record Caso(string Pergunta, string? Documento, string[]? Ferramentas, string[]? NaoUsar, string[]? Contem, string[]? NaoContem);

    const double MinimoBusca = 0.9, MinimoAgente = 0.85;

    static Caso[] Ler(string caminho) => JsonSerializer.Deserialize<Caso[]>(
        File.ReadAllText(caminho), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

    /// <summary>O documento certo está entre os 3 primeiros? Se a busca falha, o modelo não tem como acertar.</summary>
    public static bool Busca(string caminho, BuscaBm25 busca)
    {
        var casos = Ler(caminho).Where(c => c.Documento is not null).ToArray();
        int acertos = 0;
        foreach (var c in casos)
        {
            var achados = busca.Buscar(c.Pergunta).Select(a => a.Trecho.Arquivo).ToArray();
            bool ok = achados.Contains(c.Documento);
            if (ok) acertos++;
            Console.WriteLine($"{(ok ? "ok   " : "FALHA")} {c.Pergunta}{(ok ? "" : $"\n        esperado {c.Documento}, veio: {string.Join(", ", achados)}")}");
        }
        return Resumo("recall@3 da busca", acertos, casos.Length, MinimoBusca);
    }

    public static async Task<bool> AgenteAsync(string caminho, ClaudeClient cliente, BuscaBm25 busca)
    {
        var casos = Ler(caminho);
        int acertos = 0;
        foreach (var c in casos)
        {
            // Agente novo por caso: um não contamina o outro.
            var agente = new Agente(cliente, new Ferramentas(busca, "C-01", confirmar: _ => true));
            var falhas = new List<string>();
            string texto = "";
            try
            {
                var r = await agente.ResponderAsync(c.Pergunta);
                texto = r.Texto;
                string n = BuscaBm25.Normalizar(texto);
                bool Tem(string criterio) => criterio.Split('|').Any(x => n.Contains(BuscaBm25.Normalizar(x)));

                foreach (string f in c.Ferramentas ?? []) if (!r.FerramentasUsadas.Contains(f)) falhas.Add($"não usou {f}");
                foreach (string f in c.NaoUsar ?? []) if (r.FerramentasUsadas.Contains(f)) falhas.Add($"usou {f}");
                foreach (string x in c.Contem ?? []) if (!Tem(x)) falhas.Add($"faltou \"{x}\"");
                foreach (string x in c.NaoContem ?? []) if (Tem(x)) falhas.Add($"não podia ter \"{x}\"");
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
            {
                falhas.Add(e.Message);
            }

            if (falhas.Count == 0) acertos++;
            Console.WriteLine($"{(falhas.Count == 0 ? "ok   " : "FALHA")} {c.Pergunta}");
            if (falhas.Count > 0) Console.WriteLine($"        {string.Join("; ", falhas)}\n        resposta: {texto.ReplaceLineEndings(" ")}");
        }
        Console.WriteLine($"\nTokens: {cliente.TokensEntrada} de entrada, {cliente.TokensSaida} de saída");
        return Resumo("acerto do agente", acertos, casos.Length, MinimoAgente);
    }

    static bool Resumo(string nome, int acertos, int total, double minimo)
    {
        double taxa = (double)acertos / total;
        Console.WriteLine($"\n{nome}: {acertos}/{total} ({100 * taxa:F0}%), mínimo {100 * minimo:F0}%");
        return taxa >= minimo;
    }
}
