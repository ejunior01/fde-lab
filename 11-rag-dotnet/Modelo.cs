using System.Security.Cryptography;

namespace RagDotnet;

/// <summary>
/// Baixa o modelo de embeddings na primeira execução e confere o SHA-256 de cada arquivo.
/// Um arquivo de modelo é código que roda na sua máquina: sem hash conferido, não carrega.
/// </summary>
public static class Modelo
{
    const string Base = "https://huggingface.co/Xenova/multilingual-e5-small/resolve/main/";

    static readonly (string Remoto, string Local, string Sha256)[] Arquivos =
    [
        ("onnx/model_quantized.onnx", "model_quantized.onnx", "f80102d3f2a1229f387d3c81909990d8945513e347b0eab049f7de3c6f98c193"),
        ("sentencepiece.bpe.model", "sentencepiece.bpe.model", "cfc8146abe2a0488e9e2a0c56de7952f7c11ab059eca145a0a727afce0db2865"),
    ];

    public static string Pasta => Environment.GetEnvironmentVariable("RAG_MODELO")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache", "fde-lab", "multilingual-e5-small");

    public static async Task<string> GarantirAsync(Action<string>? log = null)
    {
        Directory.CreateDirectory(Pasta);
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        foreach (var (remoto, local, sha) in Arquivos)
        {
            string caminho = Path.Combine(Pasta, local);
            if (File.Exists(caminho) && await HashAsync(caminho) == sha) continue;

            log?.Invoke($"Baixando {remoto}...");
            string temporario = caminho + ".parcial";
            await using (var destino = File.Create(temporario))
            await using (var origem = await http.GetStreamAsync(Base + remoto))
                await origem.CopyToAsync(destino);

            string obtido = await HashAsync(temporario);
            if (obtido != sha)
            {
                File.Delete(temporario);
                throw new InvalidOperationException($"SHA-256 de {local} não confere (esperado {sha}, obtido {obtido}).");
            }
            File.Move(temporario, caminho, overwrite: true);
        }
        return Pasta;
    }

    static async Task<string> HashAsync(string caminho)
    {
        await using var f = File.OpenRead(caminho);
        return Convert.ToHexStringLower(await SHA256.HashDataAsync(f));
    }
}
