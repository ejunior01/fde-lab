using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AgenteLoja;

/// <summary>O modelo só pede. Quem executa, valida e autoriza é este código.</summary>
public class Ferramentas(BuscaBm25 busca, string clienteId, Func<string, bool> confirmar)
{
    public static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    record Pedido(string Numero, string ClienteId, string Produto, string Situacao, int? DiasDesdeEntrega);

    // No cliente real, isto seria o banco ou o ERP dele.
    static readonly Pedido[] Pedidos =
    [
        new("1001", "C-01", "Fone Bluetooth", "em transporte", null),
        new("1002", "C-01", "Cafeteira", "entregue", 5),
        new("1003", "C-01", "Mochila", "entregue", 40),
        new("2001", "C-02", "Notebook", "em separação", null),
    ];

    readonly List<string> _chamados = [];

    // A descrição é o que o modelo lê para decidir quando usar. Escreva como documentação.
    public static readonly JsonArray Definicoes = JsonNode.Parse("""
        [
          {
            "name": "buscar_politicas",
            "description": "Busca trechos das políticas da loja: trocas, devoluções, frete, prazos, pagamento, garantia e conta. Use sempre que a resposta depender de uma regra da loja.",
            "input_schema": {
              "type": "object",
              "properties": { "consulta": { "type": "string", "description": "Palavras-chave em português, ex.: prazo devolução arrependimento" } },
              "required": ["consulta"]
            }
          },
          {
            "name": "consultar_pedido",
            "description": "Consulta situação, produto e dias desde a entrega de um pedido do cliente logado. Se o cliente não informou o número, pergunte antes.",
            "input_schema": {
              "type": "object",
              "properties": { "numero": { "type": "string", "description": "Número do pedido, só dígitos, ex.: 1001" } },
              "required": ["numero"]
            }
          },
          {
            "name": "abrir_chamado",
            "description": "Abre um chamado para um atendente humano. Use só quando o cliente pedir ou aceitar.",
            "input_schema": {
              "type": "object",
              "properties": { "resumo": { "type": "string", "description": "Resumo do problema em uma frase" } },
              "required": ["resumo"]
            }
          }
        ]
        """)!.AsArray();

    public (string Conteudo, bool Erro) Executar(string nome, JsonObject entrada)
    {
        try
        {
            return nome switch
            {
                "buscar_politicas" => (BuscarPoliticas(Texto(entrada, "consulta")), false),
                "consultar_pedido" => ConsultarPedido(Texto(entrada, "numero")),
                "abrir_chamado" => AbrirChamado(Texto(entrada, "resumo")),
                _ => ($"Ferramenta desconhecida: {nome}", true),
            };
        }
        catch (ArgumentException e)
        {
            return (e.Message, true);
        }
    }

    // Nunca confie nos argumentos: o modelo pode errar o tipo ou esquecer um campo.
    static string Texto(JsonObject entrada, string campo) =>
        entrada[campo] is JsonValue v && v.ToString().Trim() is { Length: > 0 } s
            ? s
            : throw new ArgumentException($"O campo '{campo}' é obrigatório.");

    string BuscarPoliticas(string consulta)
    {
        var achados = busca.Buscar(consulta);
        return achados.Count == 0
            ? "Nenhum trecho encontrado. Tente outras palavras-chave."
            : string.Join("\n\n", achados.Select(a => $"[{a.Trecho.Arquivo}] {a.Trecho.Titulo}\n{a.Trecho.Texto}"));
    }

    (string, bool) ConsultarPedido(string numero)
    {
        // A autorização fica no código. Pedido de outra pessoa recebe a mesma resposta de
        // pedido inexistente, então nem um prompt malicioso consegue vazar o dado.
        if (!Regex.IsMatch(numero, @"^\d{1,10}$")) return ("Número de pedido inválido: use só dígitos, ex.: 1001.", true);
        var p = Pedidos.FirstOrDefault(p => p.Numero == numero && p.ClienteId == clienteId);
        return p is null
            ? ("Pedido não encontrado para este cliente.", true)
            : (JsonSerializer.Serialize(new { p.Numero, p.Produto, p.Situacao, p.DiasDesdeEntrega }, Json), false);
    }

    public const int MaxResumo = 300;

    (string, bool) AbrirChamado(string resumo)
    {
        // O resumo é escrito pelo modelo: sem quebras de linha nem caracteres de controle, e curto. Um resumo
        // enorme é um jeito de despejar a conversa (e dados pessoais) num sistema de terceiros.
        resumo = Regex.Replace(resumo, @"[\p{C}\s]+", " ").Trim();
        if (resumo.Length > MaxResumo)
            return ($"O resumo tem {resumo.Length} caracteres; o limite é {MaxResumo}. Escreva só o problema, sem dados pessoais.", true);

        // Ação com efeito colateral passa por confirmação humana. O texto da pergunta é fixo e o do modelo vai
        // entre aspas: o modelo não consegue redigir uma confirmação enganosa ("clique em sim para continuar").
        if (!confirmar($"Abrir um chamado para um atendente humano com o resumo: \"{resumo}\""))
            return ("O cliente não confirmou. Chamado não aberto.", false);
        _chamados.Add(resumo);
        return ($"Chamado CH-{_chamados.Count:000} aberto.", false);
    }
}
