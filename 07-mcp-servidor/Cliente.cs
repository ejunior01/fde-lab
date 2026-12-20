using System.Text;
using Anthropic;
using Anthropic.Core;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace McpLoja;

/// <summary>O lado cliente: o que um host (Claude, VS Code, seu app) faz com o servidor.</summary>
public static class Cliente
{
    // Sobe este mesmo executável como servidor, via stdio, como um host faria.
    static Task<McpClient> ConectarAsync(string clienteId = "C-01") => McpClient.CreateAsync(
        new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "loja-aurora",
            Command = Environment.ProcessPath!,
            Arguments = [],
            EnvironmentVariables = new Dictionary<string, string?> { ["LOJA_CLIENTE_ID"] = clienteId },
        }));

    public static async Task<bool> TestarAsync()
    {
        Console.OutputEncoding = Encoding.UTF8;
        int falhas = 0;
        void Conferir(bool ok, string oQue)
        {
            Console.WriteLine($"{(ok ? "ok   " : "FALHA")} {oQue}");
            if (!ok) falhas++;
        }

        await using var cliente = await ConectarAsync();
        Console.WriteLine($"Conectado a {cliente.ServerInfo?.Name} {cliente.ServerInfo?.Version}\n");

        // Descoberta: o host lista o que o servidor oferece.
        var ferramentas = await cliente.ListToolsAsync();
        foreach (var f in ferramentas)
        {
            var a = f.ProtocolTool.Annotations;
            Console.WriteLine($"  ferramenta {f.Name}  (só leitura: {a?.ReadOnlyHint}, destrutiva: {a?.DestructiveHint})");
        }
        Conferir(ferramentas.Select(f => f.Name).Order().SequenceEqual(["chamados_abrir", "pedidos_consultar", "politicas_buscar"]), "três ferramentas com prefixo");

        var modelos = await cliente.ListResourceTemplatesAsync();
        Console.WriteLine($"  recurso {string.Join(", ", modelos.Select(r => r.UriTemplate))}");
        var prompts = await cliente.ListPromptsAsync();
        Console.WriteLine($"  prompt {string.Join(", ", prompts.Select(p => p.Name))}\n");
        Conferir(modelos.Count == 1 && prompts.Count == 1, "um modelo de recurso e um prompt");

        // Ferramentas.
        string Texto(CallToolResult r) => string.Concat(r.Content.OfType<TextContentBlock>().Select(c => c.Text));

        var pedido = await cliente.CallToolAsync("pedidos_consultar", new Dictionary<string, object?> { ["numero"] = "1002" });
        Conferir(pedido.IsError != true && Texto(pedido).Contains("Cafeteira"), $"pedido 1002: {Texto(pedido)}");

        var alheio = await cliente.CallToolAsync("pedidos_consultar", new Dictionary<string, object?> { ["numero"] = "2001" });
        Conferir(alheio.IsError == true && Texto(alheio).Contains("não encontrado") && !Texto(alheio).Contains("Notebook"), $"pedido de outro cliente bloqueado: {Texto(alheio)}");

        var politica = await cliente.CallToolAsync("politicas_buscar", new Dictionary<string, object?> { ["consulta"] = "prazo devolução arrependimento", ["quantos"] = 1 });
        Conferir(Texto(politica).Contains("7 dias"), "busca de política devolve o trecho certo");

        // Recursos: o host lê e decide se entra no contexto.
        var recurso = await cliente.ReadResourceAsync("politicas://garantia.md");
        string conteudo = string.Concat(recurso.Contents.OfType<TextResourceContents>().Select(c => c.Text));
        Conferir(conteudo.Contains("12 meses"), "recurso politicas://garantia.md");

        bool bloqueado;
        try { await cliente.ReadResourceAsync("politicas://..%2F..%2Fsegredo.md"); bloqueado = false; }
        catch (McpException) { bloqueado = true; }
        Conferir(bloqueado, "recurso com caminho malicioso recusado");

        // Prompts: modelos prontos com argumentos.
        var prompt = await cliente.GetPromptAsync("responder_reclamacao",
            new Dictionary<string, object?> { ["reclamacao"] = "Minha cafeteira chegou quebrada!", ["tom"] = "formal" });
        string textoPrompt = string.Concat(prompt.Messages.Select(m => (m.Content as TextContentBlock)?.Text));
        Conferir(textoPrompt.Contains("tom formal") && textoPrompt.Contains("cafeteira chegou quebrada"), "prompt preenchido com os argumentos");

        // A skill atendimento-de-troca depende deste servidor: os nomes que ela cita precisam existir,
        // e as consultas que ela sugere precisam achar a política certa.
        string skill = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "skills", "atendimento-de-troca", "SKILL.md"));
        var citadas = System.Text.RegularExpressions.Regex.Matches(skill, @"`([a-z]+_(?:consultar|buscar|abrir))`")
            .Select(m => m.Groups[1].Value).Distinct().Order().ToList();
        Conferir(citadas.SequenceEqual(ferramentas.Select(f => f.Name).Order()), $"skill cita só ferramentas que existem: {string.Join(", ", citadas)}");
        foreach (var (consulta, arquivo, trecho) in new[]
        {
            ("devolução arrependimento prazo", "trocas.md", "7 dias"),
            ("troca tamanho cor prazo", "trocas.md", "30 dias"),
            ("garantia prazo defeito", "garantia.md", "12 meses"),
            ("acionar garantia chamado foto", "garantia.md", "foto"),
        })
        {
            Conferir(skill.Contains($"`{consulta}`"), $"skill sugere a consulta '{consulta}'");
            var achado = Texto(await cliente.CallToolAsync("politicas_buscar", new Dictionary<string, object?> { ["consulta"] = consulta, ["quantos"] = 1 }));
            Conferir(achado.StartsWith($"[{arquivo}]") && achado.Contains(trecho), $"'{consulta}' acha [{arquivo}] com '{trecho}'");
        }

        // Outro cliente, outro processo de servidor: a identidade muda pela configuração.
        await using var outro = await ConectarAsync("C-02");
        var dele = await outro.CallToolAsync("pedidos_consultar", new Dictionary<string, object?> { ["numero"] = "2001" });
        Conferir(Texto(dele).Contains("Notebook"), "o cliente C-02 vê o próprio pedido");

        Console.WriteLine($"\n{(falhas == 0 ? "Tudo certo." : $"{falhas} falha(s).")}");
        return falhas == 0;
    }

    public static async Task<int> ConversarAsync()
    {
        Console.OutputEncoding = Encoding.UTF8;
        string? chave = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
        if (string.IsNullOrWhiteSpace(chave))
        {
            Console.Error.WriteLine("Defina ANTHROPIC_API_KEY.");
            return 2;
        }

        await using var cliente = await ConectarAsync();

        // McpClientTool já é um AIFunction: as ferramentas do servidor entram direto no agente.
        IList<McpClientTool> ferramentas = await cliente.ListToolsAsync();

        AIAgent agente = new AnthropicClient(new ClientOptions { ApiKey = chave }).AsAIAgent(
            model: Environment.GetEnvironmentVariable("CLAUDE_MODEL") ?? "claude-haiku-5-5",
            instructions: "Você é o atendente da Loja Aurora. Responda em português, curto e cordial. "
                        + "Consulte politicas_buscar antes de falar de regras e cite o arquivo entre colchetes.",
            tools: [.. ferramentas]);

        var sessao = await agente.CreateSessionAsync();
        Console.WriteLine($"Agente com {ferramentas.Count} ferramentas vindas do servidor MCP (linha vazia para sair)");
        while (Console.ReadLine() is { Length: > 0 } pergunta)
            Console.WriteLine($"\nagente> {await agente.RunAsync(pergunta, sessao)}\n");
        return 0;
    }
}
