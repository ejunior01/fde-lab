using System.Numerics.Tensors;
using System.Text;

namespace RagDotnet;

public static class Testes
{
    static int _falhas;
    static void Checar(string nome, bool ok, string detalhe = "")
    {
        Console.WriteLine($"{(ok ? "OK   " : "FALHA")} {nome}{(ok || detalhe == "" ? "" : " -> " + detalhe)}");
        if (!ok) _falhas++;
    }

    public static async Task<bool> RodarAsync(EmbeddingsLocais emb, Banco banco, Func<Task<int>> indexar,
        Func<bool, Task<Dictionary<string, Dictionary<Modo, double>>>> avaliar)
    {
        Console.OutputEncoding = Encoding.UTF8;

        // 1. O tokenizador em C# produz os mesmos IDs da referência (tokenizers do Hugging Face, em Python).
        long[] esperado = [0, 41, 1294, 12, 7045, 2167, 30960, 121, 137087, 56, 32, 2];
        long[] obtido = emb.Tokenizar("query: quanto tempo tenho para devolver?");
        Checar("tokenizador igual à referência", obtido.SequenceEqual(esperado), string.Join(",", obtido));

        // 2. Embedding normalizado e com o valor da referência (ONNX Runtime em Python).
        float[] q = emb.Pergunta("quanto tempo tenho para devolver?");
        Checar("embedding com norma 1", Math.Abs(TensorPrimitives.Norm(q) - 1) < 1e-4);
        Checar("embedding igual à referência", Math.Abs(q[0] - 0.021255f) < 1e-3 && Math.Abs(q[3] + 0.127676f) < 1e-3, $"{q[0]} {q[3]}");
        float devolver = TensorPrimitives.Dot(q, emb.Trecho("O cliente pode devolver qualquer produto em até 7 dias corridos após a entrega."));
        float garantia = TensorPrimitives.Dot(q, emb.Trecho("Eletrônicos têm 12 meses de garantia."));
        Checar("o trecho sobre devolução fica mais perto que o de garantia", devolver > garantia, $"{devolver:F4} x {garantia:F4}");

        // 3. Ingestão e índice.
        Checar("ingestão: 18 seções", await indexar() == 18);
        Checar("banco: 18 trechos", await banco.ContarAsync() == 18);

        // 4. Recuperação: os limites mínimos vêm da primeira medição (veja o README).
        var t = await avaliar(false);
        var casos03 = t["casos do 03 (documento)"];
        var parafrases = t["paráfrases (seção)"];
        Checar("casos do 03: híbrida >= 95%", casos03[Modo.Hibrida] >= 0.95, casos03[Modo.Hibrida].ToString("P0"));
        Checar("paráfrases: vetorial supera lexical", parafrases[Modo.Vetorial] > parafrases[Modo.Lexical],
            $"{parafrases[Modo.Vetorial]:P0} x {parafrases[Modo.Lexical]:P0}");
        // Primeira medição: lexical 28%, vetorial 61%, híbrida 61%. O limite fica um pouco abaixo, para
        // tolerar diferenças numéricas do ONNX Runtime entre plataformas, e acima do lexical.
        Checar("paráfrases: vetorial e híbrida >= 55%", parafrases[Modo.Vetorial] >= 0.55 && parafrases[Modo.Hibrida] >= 0.55,
            $"{parafrases[Modo.Vetorial]:P0} e {parafrases[Modo.Hibrida]:P0}");

        // 5. Citações.
        Checar("citação válida passa", Citacoes.Verificar("Você tem 7 dias [1]. O frete é da loja [1].", 3).Ok);
        var inventada = Citacoes.Verificar("O prazo é de 7 dias [1] e o reembolso sai em 2 dias [5].", 3);
        Checar("citação de fonte inexistente é pega", !inventada.Ok && inventada.Inexistentes.SequenceEqual([5]));
        Checar("resposta sem citação é pega", Citacoes.Verificar("O prazo é de 7 dias.", 3).SemCitacao);
        Checar("'não sei' sem citação é aceito", Citacoes.Verificar("Não sei: as fontes não falam disso.", 3).Ok);
        var achados = await banco.BuscarAsync("prazo de devolução", emb.Pergunta("prazo de devolução"), Modo.Hibrida);
        string prompt = Citacoes.MontarPrompt("prazo de devolução", achados);
        Checar("prompt numera as fontes e marca como dado", prompt.Contains("<fonte id=\"1\"") && prompt.Contains("é dado"));

        Console.WriteLine(_falhas == 0 ? "Tudo certo." : $"{_falhas} falha(s).");
        return _falhas == 0;
    }
}
