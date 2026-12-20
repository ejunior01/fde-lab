// Observabilidade de um agente com OpenTelemetry, nas convenções gen_ai.
//
//   dotnet run              roda o agente com um modelo falso e mostra os spans e a checagem   (offline)
//   dotnet run -- otlp      também exporta para um coletor OTLP (por exemplo o Aspire Dashboard) em OTEL_EXPORTER_OTLP_ENDPOINT

using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Observabilidade;
using OpenTelemetry;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

Console.OutputEncoding = Encoding.UTF8;
const string Fonte = "LojaAurora.Agente";

var spans = new List<Activity>();
var builder = Sdk.CreateTracerProviderBuilder()
    .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("loja-aurora-atendimento"))
    .AddSource(Fonte, "*Microsoft.Extensions.AI*", "*Microsoft.Agents.AI*")
    .AddInMemoryExporter(spans);
if (args.FirstOrDefault() == "otlp") builder.AddOtlpExporter();
using (var provedor = builder.Build())
{
    var modelo = new ModeloFalso();

    [Description("Consulta um pedido do cliente logado pelo número.")]
    static string ConsultarPedido([Description("Número do pedido, só dígitos")] string numero) =>
        numero == "1001" ? "em transporte" : "não encontrado";

    // O cliente de chat e o agente são instrumentados. Dados sensíveis (prompts, argumentos, respostas)
    // ficam desligados por padrão: LOJA_TELEMETRIA_SENSIVEL=1 liga, só em desenvolvimento.
    AIAgent agente = modelo
        .AsBuilder()
        .UseOpenTelemetry(sourceName: Fonte, configure: c => c.EnableSensitiveData = Environment.GetEnvironmentVariable("LOJA_TELEMETRIA_SENSIVEL") == "1")
        .Build()
        .AsAIAgent(new ChatClientAgentOptions
        {
            Id = "atendente",
            Name = "atendente",
            ChatOptions = new() { Instructions = "Você é o atendente da Loja Aurora.", Tools = [AIFunctionFactory.Create(ConsultarPedido, "consultar_pedido")] },
        })
        .AsBuilder()
        .UseOpenTelemetry(sourceName: Fonte)
        .Build();

    using (var raiz = new ActivitySource(Fonte).StartActivity("atendimento"))
    {
        raiz?.SetTag("gen_ai.conversation.id", "conv-42");
        var resposta = await agente.RunAsync("Cadê meu pedido 1001?");
        Console.WriteLine($"Resposta: {resposta.Text}\n");
    }
    provedor.ForceFlush();
}

// Árvore de spans, com os atributos gen_ai.
var porId = spans.ToDictionary(s => s.SpanId);
void Imprimir(Activity s, int nivel)
{
    var atributos = s.TagObjects.Where(t => t.Key.StartsWith("gen_ai."))
        .Select(t => $"{t.Key}={System.Text.RegularExpressions.Regex.Replace(t.Value?.ToString() ?? "", @"\s+", " ")}");
    Console.WriteLine($"{new string(' ', nivel * 2)}{s.DisplayName}  ({s.Duration.TotalMilliseconds:F1} ms)");
    foreach (var a in atributos) Console.WriteLine($"{new string(' ', nivel * 2 + 4)}{a}");
    foreach (var f in spans.Where(x => x.ParentSpanId == s.SpanId).OrderBy(x => x.StartTimeUtc)) Imprimir(f, nivel + 1);
}
foreach (var r in spans.Where(s => !porId.ContainsKey(s.ParentSpanId)).OrderBy(s => s.StartTimeUtc)) Imprimir(r, 0);

// Checagens: é isto que um teste de observabilidade garante.
int falhas = 0;
void Checar(string nome, bool ok) { Console.WriteLine($"{(ok ? "OK   " : "FALHA")} {nome}"); if (!ok) falhas++; }
string? Tag(Activity a, string k) => a.GetTagItem(k)?.ToString();
var chamadas = spans.Where(s => Tag(s, "gen_ai.operation.name") == "chat").ToList();
Console.WriteLine();
Checar("um span de agente (invoke_agent)", spans.Count(s => Tag(s, "gen_ai.operation.name") == "invoke_agent") == 1);
Checar("dois spans de chamada ao modelo (chat)", chamadas.Count == 2);
Checar("um span de ferramenta (execute_tool consultar_pedido)",
    spans.Count(s => Tag(s, "gen_ai.operation.name") == "execute_tool" && Tag(s, "gen_ai.tool.name") == "consultar_pedido") == 1);
Checar("tokens de entrada somam 280", chamadas.Sum(s => Convert.ToInt64(s.GetTagItem("gen_ai.usage.input_tokens") ?? 0)) == 280);
Checar("todos os spans no mesmo trace", spans.Select(s => s.TraceId).Distinct().Count() == 1);
Checar("sem conteúdo sensível nos spans", spans.All(s => s.TagObjects.All(t => t.Value?.ToString()?.Contains("1001") != true)));
Console.WriteLine(falhas == 0 ? "Tudo certo." : $"{falhas} falha(s).");
return falhas == 0 ? 0 : 1;
