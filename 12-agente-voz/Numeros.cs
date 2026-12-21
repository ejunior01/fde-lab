using System.Globalization;
using System.Text.RegularExpressions;

namespace AgenteVoz;

/// <summary>Números em português: por extenso para a fala, e de volta para dígitos no que a pessoa disse.</summary>
public static partial class Numeros
{
    static readonly string[] Unidades = ["zero", "um", "dois", "três", "quatro", "cinco", "seis", "sete", "oito", "nove",
        "dez", "onze", "doze", "treze", "quatorze", "quinze", "dezesseis", "dezessete", "dezoito", "dezenove"];
    static readonly string[] Dezenas = ["", "", "vinte", "trinta", "quarenta", "cinquenta", "sessenta", "setenta", "oitenta", "noventa"];
    static readonly string[] Centenas = ["", "cento", "duzentos", "trezentos", "quatrocentos", "quinhentos", "seiscentos", "setecentos", "oitocentos", "novecentos"];

    /// <summary>0 a 999.999: 1001 = "mil e um", 1250 = "mil duzentos e cinquenta".</summary>
    public static string PorExtenso(int n)
    {
        if (n is < 0 or > 999_999) throw new ArgumentOutOfRangeException(nameof(n));
        if (n < 20) return Unidades[n];
        if (n < 100) return Dezenas[n / 10] + (n % 10 == 0 ? "" : " e " + Unidades[n % 10]);
        if (n == 100) return "cem";
        if (n < 1000) return Centenas[n / 100] + (n % 100 == 0 ? "" : " e " + PorExtenso(n % 100));
        int milhares = n / 1000, resto = n % 1000;
        string mil = milhares == 1 ? "mil" : PorExtenso(milhares) + " mil";
        if (resto == 0) return mil;
        // "e" antes do resto quando ele é menor que 100 ou uma centena redonda: mil e um, mil e duzentos.
        bool comE = resto < 100 || resto % 100 == 0;
        return mil + (comE ? " e " : " ") + PorExtenso(resto);
    }

    /// <summary>Códigos (pedido, protocolo, telefone) são lidos dígito a dígito, como numa URA.</summary>
    public static string DigitoADigito(string digitos) => string.Join(", ", digitos.Select(c => Unidades[c - '0']));

    static readonly Dictionary<string, char> Digitos = new()
    {
        ["zero"] = '0', ["um"] = '1', ["uma"] = '1', ["dois"] = '2', ["duas"] = '2', ["três"] = '3', ["tres"] = '3',
        ["quatro"] = '4', ["cinco"] = '5', ["seis"] = '6', ["meia"] = '6', ["sete"] = '7', ["oito"] = '8', ["nove"] = '9',
    };

    /// <summary>
    /// "pedido um zero zero um" vira "pedido 1001". Só sequências de dois ou mais dígitos falados viram número,
    /// para "um produto" continuar "um produto". "Meia" vale 6 dentro da sequência, como no Brasil se dita telefone.
    /// </summary>
    public static string DigitosFalados(string texto)
    {
        // O Whisper anota sons que não são fala, como "[MÚSICA DE FUNDO]" ou "(risos)": não é o que a pessoa disse.
        texto = Regex.Replace(texto, @"\[[^\]]*\]|\([^)]*\)", " ").Trim();
        // E formata números como texto escrito: "1.001" é o código 1001, não mil e um com ponto.
        texto = Regex.Replace(texto, @"\b\d{1,3}(?:\.\d{3})+\b(?!,\d)", m => m.Value.Replace(".", ""));
        // Dígitos soltos em sequência ("0 0 1") formam um código.
        texto = Regex.Replace(texto, @"\b\d(?:[ ,]+\d)+\b", m => Regex.Replace(m.Value, @"[ ,]", ""));
        var partes = Regex.Split(texto, @"(\s+|[,.;!?])").ToList();
        bool Digito(int k) => k < partes.Count && Digitos.ContainsKey(partes[k].ToLowerInvariant());
        bool Separador(int k) => k < partes.Count && (string.IsNullOrWhiteSpace(partes[k]) || partes[k] == ",");
        var saida = new List<string>();
        int i = 0;
        while (i < partes.Count)
        {
            if (!Digito(i)) { saida.Add(partes[i]); i++; continue; }
            // A sequência vai de dígito em dígito, pulando espaços e vírgulas entre eles.
            var seq = new List<char>();
            int ultimo = i, j = i;
            while (j < partes.Count)
            {
                if (Digito(j)) { seq.Add(Digitos[partes[j].ToLowerInvariant()]); ultimo = j; j++; }
                else if (Separador(j)) j++;
                else break;
            }
            if (seq.Count >= 2) { saida.Add(new string(seq.ToArray())); i = ultimo + 1; }
            else { saida.Add(partes[i]); i++; }
        }
        return string.Concat(saida);
    }

    [GeneratedRegex(@"R\$\s?(\d{1,3}(?:\.\d{3})*|\d+)(?:,(\d{2}))?")]
    private static partial Regex Dinheiro();

    /// <summary>
    /// Texto para o sintetizador: dinheiro, porcentagem, vezes e códigos longos viram palavras.
    /// Sem isso, "R$ 19,90" vira "erre cifrão dezenove vírgula noventa".
    /// </summary>
    public static string ParaFala(string texto)
    {
        texto = Dinheiro().Replace(texto, m =>
        {
            int reais = int.Parse(m.Groups[1].Value.Replace(".", ""), CultureInfo.InvariantCulture);
            int centavos = m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 0;
            string r = reais == 0 ? "" : $"{PorExtenso(reais)} {(reais == 1 ? "real" : "reais")}";
            string c = centavos == 0 ? "" : $"{PorExtenso(centavos)} {(centavos == 1 ? "centavo" : "centavos")}";
            return r != "" && c != "" ? $"{r} e {c}" : r + c;
        });
        texto = Regex.Replace(texto, @"(\d+)\s?%", m => $"{PorExtenso(int.Parse(m.Groups[1].Value))} por cento");
        texto = Regex.Replace(texto, @"\b(\d+)x\b", m => $"{PorExtenso(int.Parse(m.Groups[1].Value))} vezes");
        // Quatro dígitos ou mais sem ponto: código, lido dígito a dígito e anunciado com "número". Sem a palavra,
        // "pedido um, zero..." soa como "pedidum": o primeiro dígito gruda na palavra anterior.
        texto = Regex.Replace(texto, @"(?<!número )\b\d{4,}\b", m => "número " + DigitoADigito(m.Value));
        texto = Regex.Replace(texto, @"\b\d{1,3}\b", m => PorExtenso(int.Parse(m.Value)));
        return texto;
    }
}
