using Microsoft.Extensions.AI;

namespace Observabilidade;

/// <summary>Um IChatClient que pede a ferramenta na primeira chamada e responde na segunda. Sem rede.</summary>
public sealed class ModeloFalso : IChatClient
{
    public int Chamadas { get; private set; }

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> mensagens, ChatOptions? opcoes = null, CancellationToken ct = default)
    {
        Chamadas++;
        var resultado = mensagens.SelectMany(m => m.Contents).OfType<FunctionResultContent>().LastOrDefault();
        ChatMessage resposta = resultado is null
            ? new(ChatRole.Assistant, [new FunctionCallContent("call-1", "consultar_pedido", new Dictionary<string, object?> { ["numero"] = "1001" })])
            : new(ChatRole.Assistant, $"Seu pedido está {resultado.Result}.");
        return Task.FromResult(new ChatResponse(resposta)
        {
            ModelId = "modelo-falso",
            FinishReason = resultado is null ? ChatFinishReason.ToolCalls : ChatFinishReason.Stop,
            Usage = new UsageDetails { InputTokenCount = resultado is null ? 120 : 160, OutputTokenCount = resultado is null ? 18 : 12 },
        });
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> mensagens, ChatOptions? opcoes = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        foreach (var u in (await GetResponseAsync(mensagens, opcoes, ct)).ToChatResponseUpdates()) yield return u;
    }

    public object? GetService(Type tipo, object? chave = null) =>
        tipo == typeof(ChatClientMetadata) ? new ChatClientMetadata("falso", null, "modelo-falso") : null;

    public void Dispose() { }
}
