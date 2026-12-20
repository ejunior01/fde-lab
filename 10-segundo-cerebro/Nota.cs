using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace SegundoCerebro;

/// <summary>Uma nota: um arquivo Markdown com metadados no front matter. O Id é o nome do arquivo.</summary>
public record Nota(string Id, string Titulo, string Tipo, IReadOnlyList<string> Tags, string Fonte, string Autor,
                   string Status, DateOnly Atualizado, DateOnly? RevisarEm, string Corpo)
{
    public static readonly string[] Tipos = ["decisao", "procedimento", "conceito", "referencia"];
    public bool Aprovada => Status == "aprovada";
    public bool Vencida(DateOnly hoje) => RevisarEm is { } d && d <= hoje;

    public static Nota Ler(string caminho)
    {
        string texto = File.ReadAllText(caminho).ReplaceLineEndings("\n");
        var m = Regex.Match(texto, @"\A---\n(.*?)\n---\n(.*)\z", RegexOptions.Singleline);
        if (!m.Success) throw new FormatException($"{Path.GetFileName(caminho)}: sem front matter.");

        var campos = m.Groups[1].Value.Split('\n')
            .Select(l => l.Split(':', 2))
            .Where(p => p.Length == 2)
            .ToDictionary(p => p[0].Trim(), p => p[1].Trim());
        string Campo(string k) => campos.TryGetValue(k, out var v) && v != "" ? v : throw new FormatException($"{Path.GetFileName(caminho)}: falta '{k}'.");
        DateOnly Data(string v) => DateOnly.ParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture);

        var tags = Campo("tags").Trim('[', ']').Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new(Path.GetFileNameWithoutExtension(caminho), Campo("titulo"), Campo("tipo"), tags, Campo("fonte"),
            Campo("autor"), Campo("status"), Data(Campo("atualizado")),
            campos.TryGetValue("revisar_em", out var r) && r != "" ? Data(r) : null, m.Groups[2].Value.Trim());
    }

    public string ParaMarkdown() => $"""
        ---
        titulo: {Titulo}
        tipo: {Tipo}
        tags: [{string.Join(", ", Tags)}]
        fonte: {Fonte}
        autor: {Autor}
        status: {Status}
        atualizado: {Atualizado:yyyy-MM-dd}
        {(RevisarEm is { } d ? $"revisar_em: {d:yyyy-MM-dd}" : "")}
        ---
        {Corpo}

        """.Replace("\n\n---\n", "\n---\n");

    /// <summary>"Usar cache de prompt!" vira "usar-cache-de-prompt".</summary>
    public static string Slug(string titulo)
    {
        string semAcento = string.Concat(titulo.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));
        return Regex.Replace(semAcento.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
    }
}
