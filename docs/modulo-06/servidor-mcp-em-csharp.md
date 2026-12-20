---
title: Construindo um servidor MCP em C#
description: O exemplo 07 passo a passo, com o SDK oficial em C#, testes automatizados como cliente, integração com o Claude e com o Microsoft Agent Framework.
modulo: "Módulo 06 · MCP"
modulo_url: /modulo-06/
unidade: Unidade 2 de 3
atualizado: 2026-12-20
---

Esta unidade percorre o [exemplo 07](https://github.com/ejunior01/fde-lab/tree/main/07-mcp-servidor): as ferramentas, as políticas e um prompt da Loja Aurora expostos como servidor MCP. Tudo foi testado com o SDK `ModelContextProtocol` 2.5.0 e o protocolo 2026-07-28.

## 1. O projeto

```xml
<PackageReference Include="ModelContextProtocol" Version="2.5.0" />
<PackageReference Include="Microsoft.Extensions.Hosting" Version="10.0.0" />
```

O SDK C# é mantido em conjunto pela Microsoft e pela comunidade do MCP, e é um dos quatro SDKs de nível 1. Para servidores HTTP, existe o pacote `ModelContextProtocol.AspNetCore`.

## 2. Subir o servidor

```csharp
var builder = Host.CreateApplicationBuilder();

// Em stdio, o stdout é o canal do protocolo: qualquer Console.WriteLine quebra a comunicação.
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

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
```

> **A armadilha número um**
>
> Em stdio, **tudo** que vai para o stdout é lido como mensagem do protocolo. Um `Console.WriteLine` de depuração, ou o log padrão do .NET indo para o console, corrompe a comunicação e o host desconecta sem um erro claro. Mande todo log para o stderr.
{: .warning }

O servidor é um host .NET comum: tem injeção de dependência, configuração e logging. As classes de ferramentas recebem dependências pelo construtor.

## 3. Ferramentas

```csharp
[McpServerToolType]
public class Ferramentas(Contexto contexto)
{
    [McpServerTool(Name = "pedidos_consultar", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Consulta situação, produto e dias desde a entrega de um pedido do cliente atendido. Se o cliente não informou o número, pergunte antes.")]
    public string ConsultarPedido([Description("Número do pedido, só dígitos, ex.: 1001")] string numero)
    {
        var p = Pedidos.FirstOrDefault(p => p.Numero == numero.Trim() && p.ClienteId == contexto.ClienteId);
        if (p is null)
            throw new McpException($"Pedido {numero} não encontrado para este cliente. Confira o número (só dígitos, ex.: 1001).");
        return JsonSerializer.Serialize(new { p.Numero, p.Produto, p.Situacao, p.DiasDesdeEntrega });
    }
}
```

O que cada parte faz:

- **`[McpServerToolType]`** marca a classe. **`[McpServerTool]`** marca o método e define nome e anotações.
- **`[Description]`** vira a descrição da ferramenta e dos parâmetros no JSON Schema, gerado a partir da assinatura do método.
- **Nomes com prefixo** (`pedidos_`, `politicas_`, `chamados_`) ajudam o modelo a escolher quando há muitos servidores conectados.
- **Anotações:** `ReadOnly`, `Destructive`, `Idempotent` e `OpenWorld` viram as dicas `readOnlyHint` e afins.

### Erros: qual exceção o modelo enxerga

O teste do exemplo revelou um detalhe importante do SDK:

| Exceção lançada | O que o modelo recebe |
|---|---|
| `ArgumentException` (ou qualquer outra) | "An error occurred invoking 'pedidos_consultar'." |
| `McpException` | A mesma frase **seguida da sua mensagem** |

O SDK esconde a mensagem das exceções comuns para não vazar detalhes internos (como um stack trace com nomes de tabela). Use `McpException` para erros que o modelo **deve** ler para se corrigir, com uma mensagem que diga o que fazer.

### Identidade vem da configuração

O cliente atendido vem de `LOJA_CLIENTE_ID`, definida por quem inicia o servidor, e nunca de um argumento da ferramenta. Se o número do cliente fosse um parâmetro, o modelo (ou um prompt malicioso) poderia trocá-lo. Em servidores HTTP, a identidade vem do token de acesso, como na [unidade 3]({{ '/modulo-06/seguranca-no-mcp/' | relative_url }}).

## 4. Recursos

```csharp
[McpServerResourceType]
public class Recursos(Contexto contexto)
{
    [McpServerResource(UriTemplate = "politicas://{arquivo}", Name = "politica", MimeType = "text/markdown")]
    [Description("Uma política da loja completa, por nome de arquivo: trocas.md, entrega.md, ...")]
    public string LerPolitica(string arquivo)
    {
        if (arquivo.Contains('/') || arquivo.Contains('\\') || arquivo.Contains("..") || !arquivo.EndsWith(".md"))
            throw new ArgumentException("Use só o nome do arquivo, como trocas.md.");
        ...
    }
}
```

O parâmetro `{arquivo}` da URI vira o argumento do método. Como ele vem de fora, recebe a mesma validação contra *path traversal* da [memory tool]({{ '/modulo-03/memoria-e-compactacao/' | relative_url }}#segurança-responsabilidade-sua). No teste, `politicas://..%2F..%2Fsegredo.md` foi recusado.

## 5. Prompts

```csharp
[McpServerPromptType]
public class Prompts
{
    [McpServerPrompt(Name = "responder_reclamacao")]
    [Description("Monta o pedido para responder a uma reclamação de cliente com empatia e com base nas políticas.")]
    public static string ResponderReclamacao(
        [Description("O texto da reclamação")] string reclamacao,
        [Description("Tom desejado: formal ou informal")] string tom = "informal") => $"""
        Responda à reclamação abaixo em tom {tom}, em português, com no máximo 5 frases. ...
        <reclamacao>
        {reclamacao}
        </reclamacao>
        """;
}
```

Note o texto do usuário entre tags (`<reclamacao>`): isso ajuda o modelo a separar a instrução do dado.

## 6. Testar como cliente

Um servidor MCP se testa melhor **como um host o usaria**. O comando `dotnet run -- testar` sobe o próprio executável como servidor, por stdio, e o exercita:

```csharp
await using var cliente = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "loja-aurora",
    Command = Environment.ProcessPath!,
    EnvironmentVariables = new Dictionary<string, string?> { ["LOJA_CLIENTE_ID"] = "C-01" },
}));

var ferramentas = await cliente.ListToolsAsync();
var pedido = await cliente.CallToolAsync("pedidos_consultar", new Dictionary<string, object?> { ["numero"] = "1002" });
var recurso = await cliente.ReadResourceAsync("politicas://garantia.md");
var prompt = await cliente.GetPromptAsync("responder_reclamacao", new Dictionary<string, object?> { ["reclamacao"] = "..." });
```

Resultado real:

```
Conectado a loja-aurora 1.0.0

  ferramenta pedidos_consultar  (só leitura: True, destrutiva: )
  ferramenta politicas_buscar  (só leitura: True, destrutiva: )
  ferramenta chamados_abrir  (só leitura: False, destrutiva: False)
ok    três ferramentas com prefixo
ok    um modelo de recurso e um prompt
ok    pedido 1002: {"Numero":"1002","Produto":"Cafeteira","Situacao":"entregue","DiasDesdeEntrega":5}
ok    pedido de outro cliente bloqueado: An error occurred invoking 'pedidos_consultar': Pedido 2001 não encontrado ...
ok    busca de política devolve o trecho certo
ok    recurso politicas://garantia.md
ok    recurso com caminho malicioso recusado
ok    prompt preenchido com os argumentos
ok    o cliente C-02 vê o próprio pedido

Tudo certo.
```

> **Inspetor visual**
>
> O projeto do MCP mantém o *MCP Inspector*, uma ferramenta para conectar a um servidor e testar ferramentas, recursos e prompts pela interface. Útil para explorar servidores de terceiros.
{: .tip }

## 7. Usar o servidor

### Num host como o Claude Code ou o Claude Desktop

Publique (`dotnet publish -c Release`) e registre o executável na configuração de MCP do host:

```json
{
  "mcpServers": {
    "loja-aurora": {
      "command": "/caminho/para/McpLoja",
      "env": { "LOJA_CLIENTE_ID": "C-01" }
    }
  }
}
```

O host inicia o processo, lista as ferramentas e as oferece ao modelo.

### No seu próprio agente, com o MAF

No SDK C#, cada ferramenta listada é um `McpClientTool`, que já é um `AIFunction`. As ferramentas do servidor entram direto num agente do [Microsoft Agent Framework]({{ '/modulo-08/microsoft-agent-framework/' | relative_url }}):

```csharp
IList<McpClientTool> ferramentas = await cliente.ListToolsAsync();

AIAgent agente = new AnthropicClient(new ClientOptions { ApiKey = chave }).AsAIAgent(
    model: "claude-haiku-5-5",
    instructions: "Você é o atendente da Loja Aurora...",
    tools: [.. ferramentas]);
```

É o comando `dotnet run -- agente` do exemplo. O agente não sabe nada da loja: tudo vem do servidor.

## 8. Do local para o remoto

| | stdio (exemplo 07) | Streamable HTTP |
|---|---|---|
| Quem inicia | O host, como processo filho | Você, como serviço web |
| Usuários | Um (quem iniciou) | Muitos |
| Identidade | Configuração do processo | Token OAuth por requisição |
| Escala | Uma máquina | Várias instâncias atrás de um balanceador (graças ao protocolo sem estado) |
| Pacote no .NET | `ModelContextProtocol` | `ModelContextProtocol.AspNetCore` |

Para um cliente com muitos usuários, o caminho é HTTP com autenticação, assunto da próxima unidade.

## Verificação de conhecimento

<p class="pergunta">1. Seu servidor MCP funciona com o cliente de teste, mas o host desconecta logo depois de iniciar. O que verificar primeiro?</p>
<details markdown="1"><summary>Ver resposta</summary>
Se algo está escrevendo no stdout: um `Console.WriteLine`, ou o log padrão do .NET indo para o console. Em stdio, o stdout é o canal do protocolo, e qualquer texto fora do JSON-RPC quebra a comunicação. Mande os logs para o stderr.
</details>

<p class="pergunta">2. Uma ferramenta lança <code>ArgumentException("O CPF deve ter 11 dígitos")</code>, mas o modelo continua errando o formato. Por quê?</p>
<details markdown="1"><summary>Ver resposta</summary>
O SDK esconde a mensagem das exceções comuns, e o modelo recebe só "An error occurred invoking...". Lance `McpException` com a mensagem, para que ela chegue ao modelo e ele possa corrigir o argumento.
</details>

<p class="pergunta">3. Por que o exemplo 07 não recebe o ID do cliente como parâmetro de <code>pedidos_consultar</code>?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque parâmetros são preenchidos pelo modelo, e o modelo pode ser induzido por uma injeção de prompt a pedir dados de outro cliente. A identidade precisa vir de uma fonte confiável: a configuração do processo em stdio, ou o token de acesso em HTTP.
</details>

## Resumo

- Um servidor MCP em C# é um host .NET com `AddMcpServer`, um transporte e classes anotadas.
- Logs sempre no stderr quando o transporte é stdio.
- Use `McpException` para erros que o modelo deve ler.
- Identidade vem da configuração ou do token, nunca de argumentos.
- Teste o servidor como um cliente o usaria, e reaproveite as ferramentas direto no MAF.

## Referências

- [MCP C# SDK](https://github.com/modelcontextprotocol/csharp-sdk) e pacote [ModelContextProtocol](https://www.nuget.org/packages/ModelContextProtocol).
- Model Context Protocol. [Specification 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28).
- Model Context Protocol. [MCP Inspector](https://github.com/modelcontextprotocol/inspector).
- Código: [07-mcp-servidor](https://github.com/ejunior01/fde-lab/tree/main/07-mcp-servidor).
