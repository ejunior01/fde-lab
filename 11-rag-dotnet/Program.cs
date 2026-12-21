// RAG completo em .NET: ingestão, embeddings locais, PostgreSQL (full-text + pgvector), busca híbrida e citações.
//
//   dotnet run -- indexar                 cria a tabela e indexa as políticas do exemplo 03
//   dotnet run -- buscar "pergunta"       mostra o que cada modo de busca encontra
//   dotnet run -- avaliar                 recall@3 de cada modo, nos casos do 03 e nas paráfrases
//   dotnet run -- testar                  tudo acima, com limites mínimos; deve terminar com "Tudo certo."
//
// RAG_CONEXAO configura o banco (ex.: Host=localhost;Username=fde;Password=...;Database=fde_rag).
// O modelo de embeddings (multilingual-e5-small, 118 MB) é baixado na primeira vez, com SHA-256 conferido.

using System.Text;
using RagDotnet;

Console.OutputEncoding = Encoding.UTF8;
string raiz = AppContext.BaseDirectory;
string conexao = Environment.GetEnvironmentVariable("RAG_CONEXAO") ?? "Host=localhost;Username=postgres;Database=fde_rag";

using var emb = new EmbeddingsLocais(await Modelo.GarantirAsync(Console.Error.WriteLine));
await using var banco = new Banco(conexao);

switch (args)
{
    case ["indexar"]:
        await IndexarAsync();
        return 0;

    case ["buscar", .. var resto]:
        string pergunta = string.Join(' ', resto);
        float[] v = emb.Pergunta(pergunta);
        foreach (var modo in Enum.GetValues<Modo>())
        {
            Console.WriteLine($"== {modo}");
            foreach (var a in await banco.BuscarAsync(pergunta, v, modo))
                Console.WriteLine($"  {a.Nota:F4}  {a.Trecho.Secao}");
        }
        return 0;

    case ["avaliar"]:
        await AvaliarAsync(imprimirErros: true);
        return 0;

    case ["testar"]:
        return await Testes.RodarAsync(emb, banco, IndexarAsync, AvaliarAsync) ? 0 : 1;

    default:
        Console.Error.WriteLine("Comandos: indexar | buscar \"pergunta\" | avaliar | testar");
        return 2;
}

async Task<int> IndexarAsync()
{
    var trechos = Ingestao.DePasta(Path.Combine(raiz, "dados"));
    await banco.CriarEsquemaAsync();
    await banco.InserirAsync(trechos.Select(t => (t, emb.Trecho(t.ComContexto))));
    Console.WriteLine($"{trechos.Count} trechos indexados.");
    return trechos.Count;
}

async Task<Dictionary<string, Dictionary<Modo, double>>> AvaliarAsync(bool imprimirErros)
{
    var conjuntos = new Dictionary<string, List<Caso>>
    {
        ["casos do 03 (documento)"] = Avaliacao.Ler(Path.Combine(raiz, "evals", "casos.json")),
        ["paráfrases (seção)"] = Avaliacao.Ler(Path.Combine(raiz, "evals", "parafrases.json")),
    };
    var taxas = new Dictionary<string, Dictionary<Modo, double>>();
    foreach (var (nome, casos) in conjuntos)
    {
        var r = await Avaliacao.RodarAsync(banco, emb, casos);
        Console.WriteLine($"\n{nome}, recall@3:");
        taxas[nome] = new();
        foreach (var (modo, (acertos, total, erros)) in r)
        {
            taxas[nome][modo] = (double)acertos / total;
            Console.WriteLine($"  {modo,-9} {acertos,2}/{total} ({100.0 * acertos / total:F0}%)");
            if (imprimirErros) foreach (var e in erros) Console.WriteLine($"             erro: {e}");
        }
    }
    return taxas;
}
