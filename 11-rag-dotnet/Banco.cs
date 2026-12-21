using Npgsql;
using Pgvector;

namespace RagDotnet;

public enum Modo { Lexical, Vetorial, Hibrida }

public record Achado(Trecho Trecho, double Nota);

/// <summary>PostgreSQL como índice textual (full-text em português) e vetorial (pgvector), no mesmo lugar.</summary>
public sealed class Banco(string conexao) : IAsyncDisposable
{
    readonly NpgsqlDataSource _fonte = CriarFonte(conexao);

    static NpgsqlDataSource CriarFonte(string conexao)
    {
        var b = new NpgsqlDataSourceBuilder(conexao);
        b.UseVector();
        return b.Build();
    }

    public async Task CriarEsquemaAsync()
    {
        await using (var c = _fonte.CreateCommand("CREATE EXTENSION IF NOT EXISTS vector"))
            await c.ExecuteNonQueryAsync();
        await using var cmd = _fonte.CreateCommand($"""
            DROP TABLE IF EXISTS trechos;
            CREATE TABLE trechos (
                id        serial PRIMARY KEY,
                arquivo   text NOT NULL,
                documento text NOT NULL,
                titulo    text NOT NULL,
                texto     text NOT NULL,
                embedding vector({EmbeddingsLocais.Dimensoes}) NOT NULL,
                -- Título pesa mais que o corpo na busca textual.
                tsv tsvector GENERATED ALWAYS AS (
                    setweight(to_tsvector('portuguese', titulo), 'A') || setweight(to_tsvector('portuguese', texto), 'B')) STORED
            );
            CREATE INDEX ON trechos USING hnsw (embedding vector_cosine_ops);
            CREATE INDEX ON trechos USING gin (tsv);
            """);
        await cmd.ExecuteNonQueryAsync();
        // pgvector registra o tipo na criação da extensão: recarrega os tipos para a conexão conhecer "vector".
        await using var con = await _fonte.OpenConnectionAsync();
        await con.ReloadTypesAsync();
    }

    public async Task InserirAsync(IEnumerable<(Trecho Trecho, float[] Embedding)> itens)
    {
        await using var con = await _fonte.OpenConnectionAsync();
        await using var tx = await con.BeginTransactionAsync();
        foreach (var (t, e) in itens)
        {
            await using var cmd = new NpgsqlCommand(
                "INSERT INTO trechos (arquivo, documento, titulo, texto, embedding) VALUES ($1, $2, $3, $4, $5)", con, tx);
            cmd.Parameters.AddWithValue(t.Arquivo);
            cmd.Parameters.AddWithValue(t.Documento);
            cmd.Parameters.AddWithValue(t.Titulo);
            cmd.Parameters.AddWithValue(t.Texto);
            cmd.Parameters.AddWithValue(new Vector(e));
            await cmd.ExecuteNonQueryAsync();
        }
        await tx.CommitAsync();
    }

    // Pergunta em linguagem natural: os termos entram com OU, não com E (plainto_tsquery usa E).
    const string ConsultaTextual = "CAST(replace(plainto_tsquery('portuguese', $1)::text, '&', '|') AS tsquery)";

    static readonly Dictionary<Modo, string> Sql = new()
    {
        [Modo.Lexical] = $"""
            SELECT arquivo, documento, titulo, texto, ts_rank_cd(tsv, q) AS nota
            FROM trechos, {ConsultaTextual} q
            WHERE tsv @@ q ORDER BY nota DESC LIMIT $3
            """,
        [Modo.Vetorial] = """
            SELECT arquivo, documento, titulo, texto, 1 - (embedding <=> $2) AS nota
            FROM trechos ORDER BY embedding <=> $2 LIMIT $3
            """,
        // Reciprocal Rank Fusion (k = 60): soma 1/(60 + posição) de cada lista; quem aparece bem nas duas sobe.
        [Modo.Hibrida] = $"""
            WITH lexical AS (
                SELECT id, row_number() OVER (ORDER BY ts_rank_cd(tsv, q) DESC) AS pos
                FROM trechos, {ConsultaTextual} q WHERE tsv @@ q ORDER BY pos LIMIT 20),
            vetorial AS (
                SELECT id, row_number() OVER (ORDER BY embedding <=> $2) AS pos
                FROM trechos ORDER BY embedding <=> $2 LIMIT 20)
            SELECT t.arquivo, t.documento, t.titulo, t.texto,
                   coalesce(1.0 / (60 + l.pos), 0) + coalesce(1.0 / (60 + v.pos), 0) AS nota
            FROM lexical l FULL OUTER JOIN vetorial v ON l.id = v.id
            JOIN trechos t ON t.id = coalesce(l.id, v.id)
            ORDER BY nota DESC LIMIT $3
            """,
    };

    public async Task<List<Achado>> BuscarAsync(string pergunta, float[] embedding, Modo modo, int quantos = 3)
    {
        await using var cmd = _fonte.CreateCommand(Sql[modo]);
        cmd.Parameters.AddWithValue(pergunta);
        cmd.Parameters.AddWithValue(new Vector(embedding));
        cmd.Parameters.AddWithValue(quantos);
        var achados = new List<Achado>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            achados.Add(new(new(r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3)), Convert.ToDouble(r.GetValue(4))));
        return achados;
    }

    public async Task<long> ContarAsync()
    {
        await using var cmd = _fonte.CreateCommand("SELECT count(*) FROM trechos");
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    public ValueTask DisposeAsync() => _fonte.DisposeAsync();
}
