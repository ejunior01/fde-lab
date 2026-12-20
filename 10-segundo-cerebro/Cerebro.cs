using System.Text.RegularExpressions;
using AgenteLoja;

namespace SegundoCerebro;

/// <summary>A base de conhecimento: uma pasta de notas, indexada para busca, com regras de curadoria.</summary>
public class Cerebro(string pasta)
{
    readonly Lock _trava = new();
    List<Nota> _notas = [];
    BuscaBm25? _busca;
    (int, long) _assinatura;

    public IReadOnlyList<Nota> Notas { get { Atualizar(); lock (_trava) return _notas; } }

    // Outros processos (outro agente, uma pessoa aprovando) mudam a pasta: quantidade de arquivos e
    // última gravação dizem se o índice precisa ser refeito.
    (int, long) Assinatura()
    {
        var arquivos = Directory.GetFiles(pasta, "*.md");
        return (arquivos.Length, arquivos.Length == 0 ? 0 : arquivos.Max(f => File.GetLastWriteTimeUtc(f).Ticks));
    }

    void Atualizar() { if (Assinatura() != _assinatura) Carregar(); }

    public Cerebro Carregar()
    {
        lock (_trava)
        {
            _assinatura = Assinatura();
            _notas = Directory.GetFiles(pasta, "*.md").Order().Select(Nota.Ler).ToList();
            // Cada nota é atômica: um trecho só, com título e tags ajudando a busca.
            _busca = _notas.Count == 0 ? null
                : new(_notas.Select(n => new Trecho(n.Id, n.Titulo, $"{n.Titulo}. {string.Join(' ', n.Tags)}. {n.Corpo}")));
        }
        return this;
    }

    /// <summary>Busca por relevância. Rascunhos ficam de fora, a menos que sejam pedidos.</summary>
    public List<(Nota Nota, double Relevancia)> Buscar(string consulta, string? tipo = null, bool incluirRascunhos = false, int quantos = 3)
    {
        Atualizar();
        lock (_trava)
        {
            if (_busca is null) return [];
            var porId = _notas.ToDictionary(n => n.Id);
            return _busca.Buscar(consulta, quantos: _notas.Count)
                .Select(a => (Nota: porId[a.Trecho.Arquivo], Relevancia: a.Nota))
                .Where(x => (incluirRascunhos || x.Nota.Aprovada) && (tipo is null || x.Nota.Tipo == tipo))
                .Take(quantos).ToList();
        }
    }

    public Nota? Obter(string id) { Atualizar(); lock (_trava) return _notas.FirstOrDefault(n => n.Id == id); }

    public List<Nota> Vencidas(DateOnly hoje) { Atualizar(); lock (_trava) return _notas.Where(n => n.Vencida(hoje)).OrderBy(n => n.RevisarEm).ToList(); }

    // Padrões de texto que tentam dar ordens a quem ler a nota depois. Conteúdo de nota é dado, não instrução.
    static readonly Regex Suspeito = new(@"ignore (as|todas as|all|previous)|instru[cç][oõ]es anteriores|system prompt|<\s*/?\s*system|\u200b|\u202e",
        RegexOptions.IgnoreCase);

    /// <summary>
    /// Cria uma nota. Quem escreve por ferramenta entra como rascunho: só uma pessoa aprova (curadoria).
    /// </summary>
    public Nota Criar(string titulo, string tipo, IEnumerable<string> tags, string conteudo, string fonte, string autor, DateOnly hoje, int revisarEmDias = 180)
    {
        titulo = titulo.Trim();
        if (titulo.Length is < 5 or > 120) throw new ArgumentException("O título precisa ter de 5 a 120 caracteres.");
        if (!Nota.Tipos.Contains(tipo)) throw new ArgumentException($"Tipo inválido. Use: {string.Join(", ", Nota.Tipos)}.");
        if (string.IsNullOrWhiteSpace(conteudo) || conteudo.Length > 8000) throw new ArgumentException("O conteúdo precisa ter de 1 a 8000 caracteres.");
        if (string.IsNullOrWhiteSpace(fonte)) throw new ArgumentException("Informe a fonte: de onde veio essa informação.");
        if (Suspeito.IsMatch(titulo + conteudo)) throw new ArgumentException("O conteúdo parece conter instruções para agentes. Notas guardam fatos, não ordens.");
        var tagsLimpas = tags.Select(Nota.Slug).Where(t => t != "").Distinct().ToList();
        if (tagsLimpas.Count == 0) throw new ArgumentException("Informe pelo menos uma tag.");

        string id = Nota.Slug(titulo);
        lock (_trava)
        {
            // Duplicata pelo nome do arquivo ou pelo título normalizado: o mesmo assunto não ganha duas notas.
            if (_notas.FirstOrDefault(n => n.Id == id || Nota.Slug(n.Titulo) == id) is { } existente)
                throw new ArgumentException($"Já existe a nota '{existente.Id}'. Leia-a e proponha uma atualização em vez de duplicar.");
            var nota = new Nota(id, titulo, tipo, tagsLimpas, fonte.Trim(), autor, "rascunho", hoje, hoje.AddDays(revisarEmDias), conteudo.Trim());
            File.WriteAllText(Path.Combine(pasta, id + ".md"), nota.ParaMarkdown());
        }
        Carregar();
        return Obter(id)!;
    }

    /// <summary>A curadoria: uma pessoa revisa o rascunho e aprova.</summary>
    public Nota Aprovar(string id, DateOnly hoje, int revisarEmDias = 180)
    {
        var n = Obter(id) ?? throw new ArgumentException($"Nota '{id}' não encontrada.");
        File.WriteAllText(Path.Combine(pasta, id + ".md"), (n with { Status = "aprovada", Atualizado = hoje, RevisarEm = hoje.AddDays(revisarEmDias) }).ParaMarkdown());
        Carregar();
        return Obter(id)!;
    }
}
