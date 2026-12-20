// Servidor MCP da Loja Aurora, com o SDK oficial em C#.
//
//   dotnet run                 sobe o servidor via stdio (é assim que um host como o Claude o inicia)
//   dotnet run -- testar       sobe o servidor como processo filho e o testa como cliente MCP (offline)
//   dotnet run -- agente       um agente MAF que usa as ferramentas do servidor (precisa de ANTHROPIC_API_KEY)

using System.Text;
using AgenteLoja;
using McpLoja;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

switch (args)
{
    case []:
        await RodarServidorAsync();
        return 0;
    case ["testar"]:
        return await Cliente.TestarAsync() ? 0 : 1;
    case ["agente"]:
        return await Cliente.ConversarAsync();
    default:
        Console.Error.WriteLine("Comandos: (nenhum) | testar | agente");
        return 2;
}

static async Task RodarServidorAsync()
{
    var builder = Host.CreateApplicationBuilder();

    // Em stdio, o stdout é o canal do protocolo: qualquer Console.WriteLine quebra a comunicação.
    // Todo log vai para o stderr.
    builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

    string dados = Path.Combine(AppContext.BaseDirectory, "dados");
    builder.Services.AddSingleton(new Contexto(
        ClienteId: Environment.GetEnvironmentVariable("LOJA_CLIENTE_ID") ?? "C-01",
        Busca: BuscaBm25.DePasta(dados),
        PastaDados: dados));

    builder.Services
        .AddMcpServer(o => o.ServerInfo = new() { Name = "loja-aurora", Version = "1.0.0" })
        .WithStdioServerTransport()
        .WithTools<Ferramentas>()
        .WithResources<Recursos>()
        .WithPrompts<Prompts>();

    await builder.Build().RunAsync();
}
