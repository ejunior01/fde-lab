// O agente do exemplo 03 refeito com o Microsoft Agent Framework (MAF).
//
//   dotnet run            conversa com o agente
//   dotnet run -- eval    roda os mesmos 30 casos do exemplo 03
//
// Os dois precisam de ANTHROPIC_API_KEY.

using System.Globalization;
using System.Text;
using AgenteLoja;
using Anthropic;
using Anthropic.Core;

Console.OutputEncoding = Encoding.UTF8;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

if (args is not ([] or ["eval"]))
{
    Console.Error.WriteLine("Comandos: (nenhum) | eval");
    return 2;
}

string? chave = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
if (string.IsNullOrWhiteSpace(chave))
{
    Console.Error.WriteLine("Defina a variável de ambiente ANTHROPIC_API_KEY.");
    return 2;
}

string modelo = Environment.GetEnvironmentVariable("CLAUDE_MODEL") ?? "claude-haiku-5-5";
var cliente = new AnthropicClient(new ClientOptions
{
    ApiKey = chave,
    BaseUrl = Environment.GetEnvironmentVariable("ANTHROPIC_BASE_URL") ?? "https://api.anthropic.com",
    MaxRetries = 3, // o SDK já repete 429 e 5xx com espera crescente
});

string raiz = AppContext.BaseDirectory;
var busca = BuscaBm25.DePasta(Path.Combine(raiz, "dados"));

if (args is ["eval"])
{
    var criados = new List<AgenteMaf>();
    bool passou = await Avaliacao.AgenteAsync(Path.Combine(raiz, "evals", "casos.json"), () =>
    {
        var novo = new AgenteMaf(cliente, modelo, busca, new Ferramentas("C-01"), confirmar: _ => true);
        criados.Add(novo);
        return novo.ResponderAsync;
    });
    Console.WriteLine($"Tokens: {criados.Sum(a => a.TokensEntrada)} de entrada, {criados.Sum(a => a.TokensSaida)} de saída");
    return passou ? 0 : 1;
}

// O cliente logado vem da sessão do seu sistema, nunca do texto da conversa.
var agente = new AgenteMaf(cliente, modelo, busca, new Ferramentas(clienteId: "C-01"),
    confirmar: descricao =>
    {
        Console.Write($"\n  Confirmar? {descricao} [s/N] ");
        return Console.ReadLine()?.Trim().ToLowerInvariant() is "s" or "sim";
    },
    log: linha =>
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"  {linha}");
        Console.ResetColor();
    });

Console.WriteLine("Atendimento da Loja Aurora, versão MAF (linha vazia para sair)");
while (true)
{
    Console.Write("\nvocê> ");
    string? texto = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(texto)) break;
    try
    {
        Console.WriteLine($"\nagente> {(await agente.ResponderAsync(texto)).Texto}");
    }
    catch (Exception e) // na borda do console, qualquer falha vira aviso e a conversa segue
    {
        Console.WriteLine($"\n[erro] {e.Message}");
    }
}
Console.WriteLine($"Tokens: {agente.TokensEntrada} de entrada, {agente.TokensSaida} de saída");
return 0;
