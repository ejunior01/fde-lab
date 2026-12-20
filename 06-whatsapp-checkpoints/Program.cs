// Simula o backend de um bot de WhatsApp: cada mensagem é tratada do zero, como num webhook,
// e a conversa sobrevive em disco entre mensagens, reinícios e deploys.
//
//   dotnet run -- 5511999990000 "quero trocar a camiseta"   trata uma mensagem e termina
//   dotnet run -- 5511999990000                              modo interativo (cada linha é um "webhook" novo)
//   dotnet run -- apagar 5511999990000                       apaga a conversa (pedido de exclusão, LGPD)

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AgenteLoja;
using Anthropic;
using Anthropic.Core;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Agents.AI.Workflows.Checkpointing;

Console.OutputEncoding = Encoding.UTF8;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

string pastaConversas = Path.Combine(Environment.CurrentDirectory, ".conversas");

switch (args)
{
    case ["apagar", var numero]:
        string pasta = PastaDe(numero);
        if (Directory.Exists(pasta)) Directory.Delete(pasta, recursive: true);
        Console.WriteLine($"Conversa de {numero} apagada.");
        return 0;

    case [var numero, var mensagem]:
        return await TratarAsync(numero, mensagem) ? 0 : 1;

    case [var numero] when Telefone(numero):
        Console.WriteLine($"Conversa de {numero}. Cada linha é tratada como um webhook novo (linha vazia para sair).");
        while (Console.ReadLine() is { Length: > 0 } linha) await TratarAsync(numero, linha);
        return 0;

    default:
        Console.Error.WriteLine("Uso: <telefone> \"mensagem\" | <telefone> | apagar <telefone>");
        return 2;
}

// Isto é o que o endpoint do webhook faria a cada POST da Meta.
async Task<bool> TratarAsync(string numero, string mensagem)
{
    if (!Telefone(numero))
    {
        Console.Error.WriteLine("Telefone inválido: use só dígitos, com DDI e DDD.");
        return false;
    }
    string? chave = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
    if (string.IsNullOrWhiteSpace(chave))
    {
        Console.Error.WriteLine("Defina a variável de ambiente ANTHROPIC_API_KEY.");
        return false;
    }

    var cliente = new AnthropicClient(new ClientOptions
    {
        ApiKey = chave,
        BaseUrl = Environment.GetEnvironmentVariable("ANTHROPIC_BASE_URL") ?? "https://api.anthropic.com",
        MaxRetries = 3,
    });
    string modelo = Environment.GetEnvironmentVariable("CLAUDE_MODEL") ?? "claude-haiku-5-5";

    // Tudo é montado de novo a cada mensagem. Só o checkpoint em disco liga uma à outra.
    // Em produção, o cliente logado viria do cadastro ligado ao telefone.
    var (workflow, agentes) = Equipe.Montar(cliente, modelo, Path.Combine(AppContext.BaseDirectory, "dados"), new Ferramentas("C-01"));

    // Um diretório por telefone: apagar a conversa de alguém é apagar a pasta.
    // Em produção, troque por um ICheckpointStore em banco (Postgres, Cosmos, Redis).
    using var armazenamento = new FileSystemJsonCheckpointStore(new DirectoryInfo(PastaDe(numero)));
    var checkpoints = CheckpointManager.CreateJson(armazenamento);

    try
    {
        // O "ponteiro" da conversa: em banco, seria uma linha na tabela de conversas.
        string arquivoEstado = Path.Combine(PastaDe(numero), "estado.json");
        Estado? anterior = File.Exists(arquivoEstado) ? JsonSerializer.Deserialize<Estado>(File.ReadAllText(arquivoEstado)) : null;

        var (respostas, novo) = await Conversa.ReceberAsync(workflow, agentes, checkpoints, sessao: numero, mensagem, anterior, log: Cinza);

        // Só avança o ponteiro quando o turno deu certo. Se falhar, a próxima mensagem retoma do estado anterior.
        File.WriteAllText(arquivoEstado, JsonSerializer.Serialize(novo));
        foreach (string r in respostas) Console.WriteLine($"  >> {r}"); // aqui iria a chamada à API do WhatsApp
        return true;
    }
    catch (Exception e)
    {
        // A mensagem não foi processada. Em produção, devolva erro ao webhook para a Meta reenviar,
        // ou mande um "tive um problema, pode repetir?".
        Console.WriteLine($"  [erro] {e.Message}");
        return false;
    }
}

string PastaDe(string numero) => Path.Combine(pastaConversas, numero);

// Só dígitos: o número vira nome de pasta, então nada de "../" vindo de fora.
static bool Telefone(string s) => Regex.IsMatch(s, @"^\d{10,15}$");

static void Cinza(string linha)
{
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine($"  {linha}");
    Console.ResetColor();
}
