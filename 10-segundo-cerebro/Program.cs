// Segundo cérebro: uma base de conhecimento em Markdown, pesquisável, compartilhada por pessoas e agentes via MCP.
//
//   dotnet run                       sobe o servidor MCP via stdio (CEREBRO_PASTA e CEREBRO_AUTOR configuram)
//   dotnet run -- buscar "texto"     busca nas notas aprovadas
//   dotnet run -- revisar            lista as notas vencidas
//   dotnet run -- rascunhos          lista os rascunhos à espera de aprovação
//   dotnet run -- aprovar <id>       aprova um rascunho (curadoria feita por uma pessoa)
//   dotnet run -- testar             testa tudo, inclusive dois agentes compartilhando a base (offline)

using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SegundoCerebro;

// A pasta de verdade: CEREBRO_PASTA, ou ./notas (rodando de dentro do projeto), ou a cópia ao lado do executável.
string pasta = Environment.GetEnvironmentVariable("CEREBRO_PASTA")
    ?? (Directory.Exists("notas") ? Path.GetFullPath("notas") : Path.Combine(AppContext.BaseDirectory, "notas"));
var hoje = DateOnly.FromDateTime(DateTime.Today);

if (args is ["testar"]) return await Testes.RodarAsync() ? 0 : 1;
if (args is []) { await ServidorAsync(); return 0; }

Console.OutputEncoding = Encoding.UTF8;
var cerebro = new Cerebro(pasta).Carregar();
switch (args)
{
    case ["buscar", .. var resto]:
        foreach (var (n, r) in cerebro.Buscar(string.Join(' ', resto)))
            Console.WriteLine($"{r:F2}  [{n.Id}] {n.Titulo} ({n.Tipo})");
        return 0;
    case ["revisar"]:
        foreach (var n in cerebro.Vencidas(hoje)) Console.WriteLine($"{n.RevisarEm:yyyy-MM-dd}  [{n.Id}] {n.Titulo}");
        return 0;
    case ["rascunhos"]:
        foreach (var n in cerebro.Notas.Where(n => !n.Aprovada)) Console.WriteLine($"[{n.Id}] {n.Titulo}  (autor: {n.Autor}, fonte: {n.Fonte})");
        return 0;
    case ["aprovar", var id]:
        Console.WriteLine($"Aprovada: [{cerebro.Aprovar(id, hoje).Id}]");
        return 0;
    default:
        Console.Error.WriteLine("Comandos: (nenhum) | buscar \"texto\" | revisar | rascunhos | aprovar <id> | testar");
        return 2;
}

async Task ServidorAsync()
{
    var builder = Host.CreateApplicationBuilder();
    builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace); // stdout é do protocolo
    builder.Services.AddSingleton(new Cerebro(pasta).Carregar());
    builder.Services.AddSingleton(new Sessao(Environment.GetEnvironmentVariable("CEREBRO_AUTOR") ?? "agente-desconhecido"));
    builder.Services
        .AddMcpServer(o => o.ServerInfo = new() { Name = "segundo-cerebro", Version = "1.0.0" })
        .WithStdioServerTransport()
        .WithTools<Ferramentas>();
    await builder.Build().RunAsync();
}
