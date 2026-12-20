using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AgenteLoja;

public record Trecho(string Arquivo, string Titulo, string Texto);
public record Achado(Trecho Trecho, double Nota);

/// <summary>
/// O "R" do RAG. BM25 é busca por palavras com peso: termo raro vale mais, repetição satura
/// e texto longo é penalizado. Em produção é comum combinar com embeddings, que acham sinônimos.
/// </summary>
public partial class BuscaBm25
{
    const double K1 = 1.5, B = 0.75;

    static readonly HashSet<string> Vazias =
        [.. "a o as os um uma de do da dos das em no na nos nas por para pra com sem e ou que se eu me meu minha meus minhas voces voce como qual quais quando quanto tem ter posso pode e ao foi ser esta isso ja mais muito".Split(' ')];

    readonly Trecho[] _trechos;
    readonly Dictionary<string, int>[] _contagens;
    readonly int[] _tamanhos;
    readonly Dictionary<string, int> _emQuantos = [];
    readonly double _media;

    public BuscaBm25(IEnumerable<Trecho> trechos)
    {
        _trechos = trechos.ToArray();
        if (_trechos.Length == 0) throw new ArgumentException("Nenhum trecho para indexar.");

        // O título entra duas vezes: casar com ele é um sinal forte.
        var termos = _trechos.Select(t => Termos($"{t.Titulo} {t.Titulo} {t.Texto}").ToArray()).ToArray();
        _contagens = termos.Select(t => t.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count())).ToArray();
        _tamanhos = termos.Select(t => t.Length).ToArray();
        _media = _tamanhos.Average();
        foreach (string termo in _contagens.SelectMany(c => c.Keys))
            _emQuantos[termo] = _emQuantos.GetValueOrDefault(termo) + 1;
    }

    /// <summary>
    /// Chunking: cada seção "## " vira um trecho, para não cortar uma regra no meio.
    /// Se arquivos forem informados, só eles entram no índice.
    /// </summary>
    public static BuscaBm25 DePasta(string pasta, params string[] arquivos) => new(
        Directory.GetFiles(pasta, "*.md").Order()
            .Where(caminho => arquivos.Length == 0 || arquivos.Contains(Path.GetFileName(caminho)))
            .SelectMany(caminho =>
            File.ReadAllText(caminho).ReplaceLineEndings("\n").Split("\n## ").Skip(1).Select(secao =>
            {
                int fim = secao.IndexOf('\n');
                return new Trecho(Path.GetFileName(caminho), secao[..fim].Trim(), secao[fim..].Trim());
            })));

    public List<Achado> Buscar(string consulta, int quantos = 3)
    {
        var termos = Termos(consulta).Distinct().ToArray();
        return _trechos.Select((t, i) => new Achado(t, termos.Sum(termo => Nota(termo, i))))
            .Where(a => a.Nota > 0)
            .OrderByDescending(a => a.Nota)
            .Take(quantos)
            .ToList();
    }

    double Nota(string termo, int i)
    {
        if (!_contagens[i].TryGetValue(termo, out int freq)) return 0;
        int df = _emQuantos[termo];
        double raridade = Math.Log(1 + (_trechos.Length - df + 0.5) / (df + 0.5));
        return raridade * freq * (K1 + 1) / (freq + K1 * (1 - B + B * _tamanhos[i] / _media));
    }

    // Cortar em 5 letras é um stemming grosseiro: "devolver" e "devolução" viram "devol".
    static IEnumerable<string> Termos(string texto) =>
        Palavra().Matches(Normalizar(texto)).Select(m => m.Value)
            .Where(p => !Vazias.Contains(p))
            .Select(p => p.Length > 5 ? p[..5] : p);

    public static string Normalizar(string texto) => string.Concat(
        texto.ToLowerInvariant().Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));

    [GeneratedRegex("[a-z0-9]+")]
    private static partial Regex Palavra();
}
