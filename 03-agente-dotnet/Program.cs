// Agente de atendimento com tool use, RAG e evals. Sem NuGet.
//
//   dotnet run                       conversa com o agente        (precisa de ANTHROPIC_API_KEY)
//   dotnet run -- busca "pergunta"   mostra só o que o RAG acha   (offline)
//   dotnet run -- eval-busca         mede o RAG                   (offline)
//   dotnet run -- eval               mede o agente inteiro        (precisa de ANTHROPIC_API_KEY)
//   dotnet run -- testar-orcamento   testa o orçamento de tokens  (offline, API falsa)
//   dotnet run -- testar-voltas      testa o limite de voltas     (offline, API falsa)
//
// LOJA_ORCAMENTO_TOKENS=50000 limita os tokens por conversa (specs/001-orcamento-de-tokens).
// LOJA_MAX_VOLTAS=5 limita as chamadas ao modelo por pergunta, de 1 a 20; padrão 8 (specs/002-limite-de-voltas-configuravel).

using System.Globalization;
using System.Text;
using AgenteLoja;

Console.OutputEncoding = Encoding.UTF8;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

string raiz = AppContext.BaseDirectory;
var busca = BuscaBm25.DePasta(Path.Combine(raiz, "dados"));
string casos = Path.Combine(raiz, "evals", "casos.json");

switch (args.FirstOrDefault())
{
    case "busca":
        foreach (var r in busca.Buscar(string.Join(' ', args.Skip(1))))
            Console.WriteLine($"{r.Nota:F2}  {r.Trecho.Arquivo} > {r.Trecho.Titulo}\n      {r.Trecho.Texto.ReplaceLineEndings(" ")}\n");
        return 0;

    case "eval-busca":
        return Avaliacao.Busca(casos, busca) ? 0 : 1;

    case "testar-orcamento":
        return await TestesOrcamento.RodarAsync(busca) ? 0 : 1;

    case "testar-voltas":
        return await TestesVoltas.RodarAsync(busca) ? 0 : 1;

    case "eval":
        return CriarCliente() is { } c ? await AvaliarAsync(c) : 2;

    case null:
        return CriarCliente() is { } cliente ? await ConversarAsync(cliente) : 2;

    default:
        Console.Error.WriteLine("Comandos: (nenhum) | busca \"pergunta\" | eval-busca | eval | testar-orcamento | testar-voltas");
        return 2;
}

async Task<int> AvaliarAsync(ClaudeClient cliente)
{
    bool passou = await Avaliacao.AgenteAsync(casos,
        () => new Agente(cliente, new Ferramentas(busca, "C-01", confirmar: _ => true),
            maxVoltas: Configuracao.LerMaxVoltas(Environment.GetEnvironmentVariable("LOJA_MAX_VOLTAS"), Console.Error.WriteLine)).ResponderAsync);
    Console.WriteLine($"Tokens: {cliente.TokensEntrada} de entrada, {cliente.TokensSaida} de saída");
    return passou ? 0 : 1;
}

async Task<int> ConversarAsync(ClaudeClient cliente)
{
    // O cliente logado vem da sessão do seu sistema, nunca do texto da conversa.
    var ferramentas = new Ferramentas(busca, clienteId: "C-01", confirmar: descricao =>
    {
        Console.Write($"\n  Confirmar? {descricao} [s/N] ");
        return Console.ReadLine()?.Trim().ToLowerInvariant() is "s" or "sim";
    });
    var agente = new Agente(cliente, ferramentas, log: linha =>
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"  {linha}");
        Console.ResetColor();
    },
    orcamento: Configuracao.LerOrcamento(Environment.GetEnvironmentVariable("LOJA_ORCAMENTO_TOKENS")),
    maxVoltas: Configuracao.LerMaxVoltas(Environment.GetEnvironmentVariable("LOJA_MAX_VOLTAS"), Console.Error.WriteLine));

    Console.WriteLine("Atendimento da Loja Aurora (linha vazia para sair)");
    while (true)
    {
        Console.Write("\nvocê> ");
        string? texto = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(texto)) break;
        try
        {
            Console.WriteLine($"\nagente> {(await agente.ResponderAsync(texto)).Texto}");
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            Console.WriteLine($"\n[erro na API] {e.Message}");
        }
    }
    Console.WriteLine($"Tokens: {cliente.TokensEntrada} de entrada, {cliente.TokensSaida} de saída");
    return 0;
}

static ClaudeClient? CriarCliente()
{
    string? chave = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
    if (string.IsNullOrWhiteSpace(chave))
    {
        Console.Error.WriteLine("Defina a variável de ambiente ANTHROPIC_API_KEY. Sem ela, use: busca ou eval-busca.");
        return null;
    }
    return new ClaudeClient(chave,
        Environment.GetEnvironmentVariable("CLAUDE_MODEL") ?? "claude-haiku-5-5",
        Environment.GetEnvironmentVariable("ANTHROPIC_BASE_URL") ?? "https://api.anthropic.com");
}
