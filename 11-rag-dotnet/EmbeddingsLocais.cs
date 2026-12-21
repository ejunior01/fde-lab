using System.Numerics.Tensors;
using Microsoft.Extensions.AI;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Microsoft.ML.Tokenizers;

namespace RagDotnet;

/// <summary>
/// Embeddings multilíngues rodando na máquina: multilingual-e5-small (quantizado, ONNX), 384 dimensões.
/// Implementa IEmbeddingGenerator, então pode ser trocado por um provedor (Ollama, OpenAI, Voyage) sem mudar o resto.
/// </summary>
public sealed class EmbeddingsLocais : IEmbeddingGenerator<string, Embedding<float>>
{
    public const int Dimensoes = 384;
    const int MaxTokens = 512;
    readonly InferenceSession _sessao;
    readonly SentencePieceTokenizer _tokenizador;

    public EmbeddingsLocais(string pastaModelo)
    {
        _sessao = new InferenceSession(Path.Combine(pastaModelo, "model_quantized.onnx"));
        using var spm = File.OpenRead(Path.Combine(pastaModelo, "sentencepiece.bpe.model"));
        _tokenizador = SentencePieceTokenizer.Create(spm, false, false);
    }

    /// <summary>
    /// IDs no vocabulário do XLM-RoBERTa: o modelo foi treinado com a numeração do fairseq, deslocada em 1
    /// em relação ao SentencePiece, com &lt;s&gt;=0, &lt;pad&gt;=1, &lt;/s&gt;=2 e &lt;unk&gt;=3.
    /// </summary>
    public long[] Tokenizar(string texto)
    {
        var ids = _tokenizador.EncodeToIds(texto).Take(MaxTokens - 2).Select(id => id == 0 ? 3L : id + 1L);
        return [0L, .. ids, 2L];
    }

    float[] Gerar(string texto)
    {
        long[] ids = Tokenizar(texto);
        int n = ids.Length;
        var entrada = new DenseTensor<long>(ids, [1, n]);
        var mascara = new DenseTensor<long>(Enumerable.Repeat(1L, n).ToArray(), [1, n]);
        var tipos = new DenseTensor<long>(new long[n], [1, n]);
        using var saida = _sessao.Run(
        [
            NamedOnnxValue.CreateFromTensor("input_ids", entrada),
            NamedOnnxValue.CreateFromTensor("attention_mask", mascara),
            NamedOnnxValue.CreateFromTensor("token_type_ids", tipos),
        ]);
        var h = saida.First().AsTensor<float>(); // [1, n, 384]

        // Média dos vetores dos tokens, depois normalização: o cosseno vira produto escalar.
        var v = new float[Dimensoes];
        for (int t = 0; t < n; t++)
            for (int d = 0; d < Dimensoes; d++) v[d] += h[0, t, d];
        for (int d = 0; d < Dimensoes; d++) v[d] /= n;
        float norma = TensorPrimitives.Norm(v);
        TensorPrimitives.Divide(v, norma, v);
        return v;
    }

    /// <summary>O e5 foi treinado com prefixos: "query: " para perguntas, "passage: " para documentos.</summary>
    public float[] Pergunta(string texto) => Gerar("query: " + texto);
    public float[] Trecho(string texto) => Gerar("passage: " + texto);

    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<string> valores,
        EmbeddingGenerationOptions? opcoes = null, CancellationToken ct = default) =>
        Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(valores.Select(v => new Embedding<float>(Gerar(v)))));

    public object? GetService(Type tipo, object? chave = null) =>
        tipo == typeof(EmbeddingGeneratorMetadata) ? new EmbeddingGeneratorMetadata("local", null, "multilingual-e5-small", Dimensoes) : null;

    public void Dispose() => _sessao.Dispose();
}
