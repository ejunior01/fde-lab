using System.ComponentModel;
using Microsoft.Extensions.AI;

namespace AgenteLoja;

/// <summary>
/// No MAF, ferramenta é um método C# comum. O framework gera o JSON Schema a partir
/// da assinatura e dos [Description], que no exemplo 03 escrevemos à mão.
/// </summary>
public class Ferramentas(string clienteId)
{
    public record Pedido(string Numero, string Produto, string Situacao, int? DiasDesdeEntrega);

    // No cliente real, isto seria o banco ou o ERP dele.
    static readonly (string ClienteId, Pedido Pedido)[] Pedidos =
    [
        ("C-01", new("1001", "Fone Bluetooth", "em transporte", null)),
        ("C-01", new("1002", "Cafeteira", "entregue", 5)),
        ("C-01", new("1003", "Mochila", "entregue", 40)),
        ("C-02", new("2001", "Notebook", "em separação", null)),
    ];

    readonly List<string> _chamados = [];

    public IList<AITool> Todas() => [ConsultaDePedido, AberturaDeChamado];

    public AITool ConsultaDePedido => AIFunctionFactory.Create(ConsultarPedido, "consultar_pedido");

    // Efeito colateral: este invólucro faz o agente parar e pedir aprovação antes de executar.
    public AITool AberturaDeChamado => new ApprovalRequiredAIFunction(AIFunctionFactory.Create(AbrirChamado, "abrir_chamado"));

    [Description("Consulta situação, produto e dias desde a entrega de um pedido do cliente logado. Se o cliente não informou o número, pergunte antes.")]
    object ConsultarPedido([Description("Número do pedido, só dígitos, ex.: 1001")] string numero)
    {
        // A autorização continua sendo sua: o framework não sabe de quem é o pedido.
        var achado = Pedidos.FirstOrDefault(p => p.ClienteId == clienteId && p.Pedido.Numero == numero.Trim());
        return achado.Pedido is { } pedido ? pedido : "Pedido não encontrado para este cliente.";
    }

    [Description("Abre um chamado para um atendente humano. Use só quando o cliente pedir ou aceitar.")]
    string AbrirChamado([Description("Resumo do problema em uma frase")] string resumo)
    {
        _chamados.Add(resumo);
        return $"Chamado CH-{_chamados.Count:000} aberto.";
    }
}
