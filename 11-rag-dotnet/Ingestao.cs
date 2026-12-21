using System.Text.RegularExpressions;

namespace RagDotnet;

/// <summary>Um trecho indexável: uma seção de um documento.</summary>
public record Trecho(string Arquivo, string Documento, string Titulo, string Texto)
{
    public string Secao => $"{Arquivo} > {Titulo}";

    /// <summary>
    /// O texto que vira embedding leva o documento e a seção na frente: uma versão barata do
    /// Contextual Retrieval (módulo 09). "O prazo conta a partir da entrega" sozinho não diz de que prazo.
    /// </summary>
    public string ComContexto => $"{Documento} > {Titulo}. {Texto}";
}

public static class Ingestao
{
    /// <summary>Chunking por estrutura: cada seção "## " de um Markdown vira um trecho.</summary>
    public static List<Trecho> DePasta(string pasta) =>
        Directory.GetFiles(pasta, "*.md").Order().SelectMany(Dividir).ToList();

    public static IEnumerable<Trecho> Dividir(string caminho)
    {
        string texto = File.ReadAllText(caminho).ReplaceLineEndings("\n");
        string arquivo = Path.GetFileName(caminho);
        string documento = Regex.Match(texto, @"^# (.+)$", RegexOptions.Multiline) is { Success: true } m ? m.Groups[1].Value.Trim() : arquivo;
        foreach (Match s in Regex.Matches(texto, @"^## ([^\n]+)\n(.*?)(?=^## |\z)", RegexOptions.Multiline | RegexOptions.Singleline))
        {
            string corpo = Regex.Replace(s.Groups[2].Value, @"\s+", " ").Trim();
            if (corpo.Length > 0) yield return new(arquivo, documento, s.Groups[1].Value.Trim(), corpo);
        }
    }
}
