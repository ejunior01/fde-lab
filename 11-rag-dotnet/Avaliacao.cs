using System.Text.Json;

namespace RagDotnet;

public record Caso(string Pergunta, string? Secao = null, string? Documento = null);

/// <summary>recall@k: a seção (ou o documento) esperada aparece entre os k primeiros?</summary>
public static class Avaliacao
{
    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public static List<Caso> Ler(string caminho) =>
        JsonSerializer.Deserialize<List<Caso>>(File.ReadAllText(caminho), Json)!.Where(c => c.Secao is not null || c.Documento is not null).ToList();

    public static async Task<Dictionary<Modo, (int Acertos, int Total, List<string> Erros)>> RodarAsync(
        Banco banco, EmbeddingsLocais emb, IReadOnlyList<Caso> casos, int k = 3)
    {
        var resultado = Enum.GetValues<Modo>().ToDictionary(m => m, _ => (Acertos: 0, Total: casos.Count, Erros: new List<string>()));
        foreach (var caso in casos)
        {
            float[] v = emb.Pergunta(caso.Pergunta);
            foreach (var modo in Enum.GetValues<Modo>())
            {
                var achados = await banco.BuscarAsync(caso.Pergunta, v, modo, k);
                bool ok = caso.Secao is not null
                    ? achados.Any(a => a.Trecho.Secao == caso.Secao)
                    : achados.Any(a => a.Trecho.Arquivo == caso.Documento);
                var r = resultado[modo];
                if (ok) r.Acertos++; else r.Erros.Add(caso.Pergunta);
                resultado[modo] = r;
            }
        }
        return resultado;
    }
}
