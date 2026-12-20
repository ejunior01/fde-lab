namespace AgenteLoja;

/// <summary>Leitura das variáveis de ambiente do agente. Valor inválido nunca derruba o atendimento.</summary>
public static class Configuracao
{
    public const int VoltasPadrao = 8;

    /// <summary>Spec 001, R6: ausente, vazio, não numérico ou menor ou igual a zero = sem orçamento.</summary>
    public static long? LerOrcamento(string? valor) =>
        long.TryParse(valor, out long n) && n > 0 ? n : null;

    /// <summary>Spec 002, R3 e R4: ausente = 8; fora de 1 a 20 ou inválido = 8, com aviso.</summary>
    public static int LerMaxVoltas(string? valor, Action<string>? aviso = null)
    {
        if (string.IsNullOrWhiteSpace(valor)) return VoltasPadrao;
        if (int.TryParse(valor.Trim(), out int n) && n is >= 1 and <= 20) return n;
        aviso?.Invoke($"LOJA_MAX_VOLTAS={valor} é inválido (use um inteiro de 1 a 20). Usando {VoltasPadrao}.");
        return VoltasPadrao;
    }
}
