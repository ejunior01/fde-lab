// Atendimento multiagente com handoff no Microsoft Agent Framework.
//
//   dotnet run                 conversa                                   (precisa de ANTHROPIC_API_KEY)
//   dotnet run -- grafo        mostra o grafo do workflow em Mermaid      (offline)
//   dotnet run -- eval-rotas   mede se cada pergunta chega ao especialista certo
//   dotnet run -- eval         roda os mesmos 30 casos dos exemplos 03 e 04

using System.Globalization;
using System.Text;
using System.Text.Json;
using AgenteLoja;
using Anthropic;
using Anthropic.Core;
using Microsoft.Agents.AI.Workflows;

Console.OutputEncoding = Encoding.UTF8;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

if (args is not ([] or ["grafo"] or ["eval"] or ["eval-rotas"]))
{
    Console.Error.WriteLine("Comandos: (nenhum) | grafo | eval-rotas | eval");
    return 2;
}

string? chave = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
if (string.IsNullOrWhiteSpace(chave) && args is not ["grafo"])
{
    Console.Error.WriteLine("Defina a variável de ambiente ANTHROPIC_API_KEY. Sem ela, use: grafo");
    return 2;
}

string modelo = Environment.GetEnvironmentVariable("CLAUDE_MODEL") ?? "claude-haiku-5-5";
var cliente = new AnthropicClient(new ClientOptions
{
    ApiKey = chave ?? "sem-chave", // montar o grafo não chama a API
    BaseUrl = Environment.GetEnvironmentVariable("ANTHROPIC_BASE_URL") ?? "https://api.anthropic.com",
    MaxRetries = 3,
});
string raiz = AppContext.BaseDirectory;

// O cliente logado vem da sessão do seu sistema, nunca do texto da conversa.
Atendimento Novo(Func<string, bool> confirmar, Action<string>? log = null)
{
    var (workflow, agentes) = Equipe.Montar(cliente, modelo, Path.Combine(raiz, "dados"), new Ferramentas("C-01"));
    return new Atendimento(workflow, agentes, confirmar, log);
}

switch (args)
{
    case ["grafo"]:
        var (grafo, _) = Equipe.Montar(cliente, modelo, Path.Combine(raiz, "dados"), new Ferramentas("C-01"));
        Console.WriteLine(grafo.ToMermaidString());
        return 0;

    case ["eval"]:
        // Mesmos critérios do 03 e do 04. O texto avaliado junta todas as falas do turno.
        return await Avaliacao.AgenteAsync(Path.Combine(raiz, "evals", "casos.json"), () =>
        {
            var atendimento = Novo(confirmar: _ => true);
            return async pergunta =>
            {
                var t = await atendimento.ResponderAsync(pergunta);
                return new Resposta(t.Texto, t.Ferramentas);
            };
        }) ? 0 : 1;

    case ["eval-rotas"]:
        return await AvaliarRotasAsync(Path.Combine(raiz, "evals", "rotas.json")) ? 0 : 1;
}

var atendimento = Novo(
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

Console.WriteLine("Atendimento da Loja Aurora, versão multiagente (linha vazia para sair)");
while (true)
{
    Console.Write("\nvocê> ");
    string? texto = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(texto)) break;
    try
    {
        var turno = await atendimento.ResponderAsync(texto);
        foreach (var fala in turno.Falas) Console.WriteLine($"\n{fala.Agente}> {fala.Texto}");
    }
    catch (Exception e) // na borda do console, qualquer falha vira aviso e a conversa segue
    {
        Console.WriteLine($"\n[erro] {e.Message}");
    }
}
return 0;

// Eval de roteamento: em sistema multiagente, mandar para o lugar errado é a falha número um.
async Task<bool> AvaliarRotasAsync(string caminho)
{
    var casos = JsonSerializer.Deserialize<CasoRota[]>(File.ReadAllText(caminho), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    int acertos = 0;
    foreach (var c in casos)
    {
        var atendimento = Novo(confirmar: _ => true);
        var falhas = new List<string>();
        try
        {
            var t = await atendimento.ResponderAsync(c.Pergunta);
            if (t.Especialista != c.Especialista) falhas.Add($"foi para {t.Especialista}, esperado {c.Especialista}");
            if (c.Depois is not null)
            {
                // Segunda mensagem: deve continuar com o mesmo especialista, sem voltar à triagem.
                var t2 = await atendimento.ResponderAsync(c.Depois);
                if (t2.Especialista != c.Especialista) falhas.Add($"na continuação foi para {t2.Especialista}");
            }
        }
        catch (Exception e)
        {
            falhas.Add(e.Message);
        }
        if (falhas.Count == 0) acertos++;
        Console.WriteLine($"{(falhas.Count == 0 ? "ok   " : "FALHA")} {c.Pergunta}{(c.Depois is null ? "" : $" -> {c.Depois}")}");
        if (falhas.Count > 0) Console.WriteLine($"        {string.Join("; ", falhas)}");
    }
    double taxa = (double)acertos / casos.Length;
    Console.WriteLine($"\nroteamento: {acertos}/{casos.Length} ({100 * taxa:F0}%), mínimo 90%");
    return taxa >= 0.9;
}

record CasoRota(string Pergunta, string Especialista, string? Depois);
