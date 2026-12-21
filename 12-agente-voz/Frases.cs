using System.Text;
using System.Text.RegularExpressions;

namespace AgenteVoz;

/// <summary>
/// Junta os pedaços que o modelo gera e solta cada frase assim que ela termina, para o sintetizador começar
/// a falar antes de a resposta inteira existir. É o que mais reduz o tempo até o primeiro áudio.
/// </summary>
public static class Frases
{
    static readonly HashSet<string> Abreviacoes = ["sr", "sra", "dr", "dra", "ex", "etc", "nº", "n"];

    public static async IAsyncEnumerable<string> DividirAsync(IAsyncEnumerable<string> pedacos)
    {
        var buffer = new StringBuilder();
        await foreach (var p in pedacos)
        {
            buffer.Append(p);
            while (ProximoFim(buffer.ToString()) is int fim)
            {
                string frase = buffer.ToString(0, fim + 1).Trim();
                buffer.Remove(0, fim + 1);
                if (frase.Length > 0) yield return frase;
            }
        }
        string resto = buffer.ToString().Trim();
        if (resto.Length > 0) yield return resto;
    }

    /// <summary>Índice do fim da primeira frase completa, ou null se ainda não dá para saber.</summary>
    static int? ProximoFim(string s)
    {
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] is not ('.' or '!' or '?')) continue;
            // Precisa ver o caractere seguinte: "19." pode virar "19.90" no próximo pedaço.
            if (i + 1 >= s.Length) return null;
            if (!char.IsWhiteSpace(s[i + 1])) continue;                       // "1.000", "R$ 19,90."
            string anterior = Regex.Match(s[..i], @"(\w+)$").Groups[1].Value.ToLowerInvariant();
            if (s[i] == '.' && Abreviacoes.Contains(anterior)) continue;      // "Sr. Silva"
            return i;
        }
        return null;
    }
}
