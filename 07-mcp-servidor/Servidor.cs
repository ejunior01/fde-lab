using System.ComponentModel;
using System.Text.Json;
using AgenteLoja;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace McpLoja;

/// <summary>Configuração do servidor. Vem do processo (variáveis de ambiente), nunca dos argumentos do modelo.</summary>
public record Contexto(string ClienteId, BuscaBm25 Busca, string PastaDados);

/// <summary>
/// Ferramentas: ações que o modelo pode pedir. Nomes com prefixo por recurso (pedidos_, politicas_, chamados_)
/// e anotações que dizem ao cliente o que é só leitura e o que muda algo.
/// </summary>
[McpServerToolType]
public class Ferramentas(Contexto contexto)
{
    record Pedido(string Numero, string ClienteId, string Produto, string Situacao, int? DiasDesdeEntrega);

    static readonly Pedido[] Pedidos =
    [
        new("1001", "C-01", "Fone Bluetooth", "em transporte", null),
        new("1002", "C-01", "Cafeteira", "entregue", 5),
        new("1003", "C-01", "Mochila", "entregue", 40),
        new("2001", "C-02", "Notebook", "em separação", null),
    ];

    static int _ultimoChamado;

    [McpServerTool(Name = "pedidos_consultar", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Consulta situação, produto e dias desde a entrega de um pedido do cliente atendido. Se o cliente não informou o número, pergunte antes.")]
    public string ConsultarPedido([Description("Número do pedido, só dígitos, ex.: 1001")] string numero)
    {
        // A identidade vem da configuração do servidor. Um pedido de outra pessoa recebe a mesma
        // resposta de um pedido inexistente, então nenhum argumento do modelo consegue vazar o dado.
        var p = Pedidos.FirstOrDefault(p => p.Numero == numero.Trim() && p.ClienteId == contexto.ClienteId);
        // McpException tem a mensagem repassada ao modelo, que pode se corrigir. Outras exceções viram
        // um erro genérico ("An error occurred invoking..."), para não vazar detalhes internos.
        if (p is null)
            throw new McpException($"Pedido {numero} não encontrado para este cliente. Confira o número (só dígitos, ex.: 1001).");
        return JsonSerializer.Serialize(new { p.Numero, p.Produto, p.Situacao, p.DiasDesdeEntrega });
    }

    [McpServerTool(Name = "politicas_buscar", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Busca trechos das políticas da loja (trocas, devoluções, frete, prazos, pagamento, garantia, conta). Use antes de responder sobre qualquer regra.")]
    public string BuscarPoliticas(
        [Description("Palavras-chave em português, ex.: prazo devolução arrependimento")] string consulta,
        [Description("Quantos trechos devolver, de 1 a 5")] int quantos = 3)
    {
        var achados = contexto.Busca.Buscar(consulta, Math.Clamp(quantos, 1, 5));
        return achados.Count == 0
            ? "Nenhum trecho encontrado. Tente outras palavras-chave."
            : string.Join("\n\n", achados.Select(a => $"[{a.Trecho.Arquivo}] {a.Trecho.Titulo}\n{a.Trecho.Texto}"));
    }

    [McpServerTool(Name = "chamados_abrir", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Abre um chamado para um atendente humano. Use só quando o cliente pedir ou aceitar.")]
    public string AbrirChamado([Description("Resumo do problema em uma frase")] string resumo) =>
        $"Chamado CH-{Interlocked.Increment(ref _ultimoChamado):000} aberto para {contexto.ClienteId}: {resumo}";
}

/// <summary>Recursos: dados que o cliente (a aplicação) pode ler e decidir se coloca no contexto.</summary>
[McpServerResourceType]
public class Recursos(Contexto contexto)
{
    [McpServerResource(UriTemplate = "politicas://{arquivo}", Name = "politica", MimeType = "text/markdown")]
    [Description("Uma política da loja completa, por nome de arquivo: trocas.md, entrega.md, pagamento.md, garantia.md ou conta.md.")]
    public string LerPolitica(string arquivo)
    {
        // Mesmo cuidado da memory tool: o nome vem de fora, então nada de caminhos.
        if (arquivo.Contains('/') || arquivo.Contains('\\') || arquivo.Contains("..") || !arquivo.EndsWith(".md"))
            throw new ArgumentException("Use só o nome do arquivo, como trocas.md.");
        string caminho = Path.Combine(contexto.PastaDados, arquivo);
        return File.Exists(caminho) ? File.ReadAllText(caminho) : throw new ArgumentException($"Política {arquivo} não existe.");
    }
}

/// <summary>Prompts: modelos prontos que o usuário escolhe (por exemplo, num menu ou com "/").</summary>
[McpServerPromptType]
public class Prompts
{
    [McpServerPrompt(Name = "responder_reclamacao")]
    [Description("Monta o pedido para responder a uma reclamação de cliente com empatia e com base nas políticas.")]
    public static string ResponderReclamacao(
        [Description("O texto da reclamação")] string reclamacao,
        [Description("Tom desejado: formal ou informal")] string tom = "informal") =>
        $"""
        Responda à reclamação abaixo em tom {tom}, em português, com no máximo 5 frases.
        Antes, consulte politicas_buscar e use só o que encontrar. Ofereça abrir um chamado se não resolver.

        <reclamacao>
        {reclamacao}
        </reclamacao>
        """;
}
