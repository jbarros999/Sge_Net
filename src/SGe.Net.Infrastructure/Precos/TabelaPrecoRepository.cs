using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Precos;

namespace SGe.Net.Infrastructure.Precos;

/// <summary>
/// Acesso a tab_tabprecos + tab_tabprecositens via Dapper. Master-detail fiel ao clsTabPrecos:
/// cabeçalho (margens) + itens por produto (preços derivados de custo × margem). Soft-delete via idStatus.
/// </summary>
public sealed class TabelaPrecoRepository(string connectionString) : ITabelaPrecoRepository
{
    private static readonly Dictionary<string, string> ColunasOrdenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["descricao"] = "t.Descricao",
        ["codigo"] = "t.Codigo",
        ["margemVenda"] = "t.MargemVenda",
        ["status"] = "t.idStatus",
    };

    public async Task<PagedResult<TabelaPrecoListItem>> ListarAsync(TabelaPrecoFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        string coluna = ColunasOrdenacao.TryGetValue(filtro.OrdenarPor, out var col) ? col : "t.Descricao";
        string direcao = filtro.Descendente ? "DESC" : "ASC";

        bool temTermo = !string.IsNullOrWhiteSpace(filtro.Termo);
        string where = temTermo ? "WHERE t.Codigo LIKE @termo OR t.Descricao LIKE @termo" : "";

        var par = new DynamicParameters();
        if (temTermo) par.Add("termo", $"%{filtro.Termo!.Trim()}%");
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string sql = $"""
            SELECT COUNT(*) FROM tab_tabprecos t {where};
            SELECT t.idTabPreco AS Id, COALESCE(t.Codigo,'') AS Codigo, COALESCE(t.Descricao,'') AS Descricao,
                   CAST(t.MargemVenda AS DECIMAL(9,2)) AS MargemVenda,
                   (SELECT COUNT(*) FROM tab_tabprecositens i WHERE i.idTabPreco = t.idTabPreco) AS QtdItens,
                   COALESCE(s.Descricao,'') AS StatusDescricao, (t.idStatus <> 72) AS Ativo
            FROM tab_tabprecos t
            LEFT JOIN cad_status s ON s.idStatus = t.idStatus
            {where}
            ORDER BY {coluna} {direcao}, t.idTabPreco {direcao}
            LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<TabelaPrecoListItem>()).AsList();
        return new PagedResult<TabelaPrecoListItem>(itens, total, pagina, tamanho);
    }

    public async Task<TabelaPrecoDetalhe?> ObterAsync(int id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT t.idTabPreco AS Id, COALESCE(t.Codigo,'') AS Codigo, COALESCE(t.Descricao,'') AS Descricao,
                   t.idCategoria AS IdCategoria, CAST(t.MargemVenda AS DECIMAL(9,2)) AS MargemVenda,
                   CAST(t.MargemMinima AS DECIMAL(9,2)) AS MargemMinima, CAST(t.MargemMaxima AS DECIMAL(9,2)) AS MargemMaxima,
                   t.idStatus AS IdStatus
            FROM tab_tabprecos t WHERE t.idTabPreco = @id;

            SELECT i.idProduto AS IdProduto, CAST(i.PrecoVenda AS DECIMAL(12,3)) AS PrecoVenda,
                   CAST(i.PrecoMinimo AS DECIMAL(12,3)) AS PrecoMinimo, CAST(i.PrecoMaximo AS DECIMAL(12,3)) AS PrecoMaximo,
                   CAST(i.CustoMedio AS DECIMAL(12,3)) AS CustoMedio,
                   COALESCE(p.CODIGO,'') AS CodigoProduto, COALESCE(p.DescrEstoque,'') AS Produto
            FROM tab_tabprecositens i
            LEFT JOIN cad_produtos p ON p.idProduto = i.idProduto
            WHERE i.idTabPreco = @id
            ORDER BY p.DescrEstoque;
            """;
        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, new { id }, cancellationToken: ct));

        TabelaPrecoDetalhe? mestre = await multi.ReadSingleOrDefaultAsync<TabelaPrecoDetalhe>();
        if (mestre is null) return null;
        var itens = (await multi.ReadAsync<ItemPreco>()).AsList();
        return mestre with { Itens = itens };
    }

    public async Task<int> CriarAsync(TabelaPrecoGravacao t, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        const string insert = """
            INSERT INTO tab_tabprecos (idStatus, idCategoria, idGUID, Codigo, Descricao, MargemVenda, MargemMinima, MargemMaxima)
            VALUES (@ativo, @IdCategoria, UUID(), @Codigo, @Descricao, @MargemVenda, @MargemMinima, @MargemMaxima);
            SELECT LAST_INSERT_ID();
            """;
        var par = ParametrosHeader(t);
        par.Add("ativo", TabelaPrecoGravacao.StatusAtivo);
        long id = await cnn.ExecuteScalarAsync<long>(new CommandDefinition(insert, par, tx, cancellationToken: ct));

        await RegravarItensAsync(cnn, tx, (int)id, t, ct);
        await tx.CommitAsync(ct);
        return (int)id;
    }

    public async Task<bool> AtualizarAsync(int id, TabelaPrecoGravacao t, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        const string update = """
            UPDATE tab_tabprecos SET idCategoria = @IdCategoria, Codigo = @Codigo, Descricao = @Descricao,
                MargemVenda = @MargemVenda, MargemMinima = @MargemMinima, MargemMaxima = @MargemMaxima
            WHERE idTabPreco = @id
            """;
        var par = ParametrosHeader(t);
        par.Add("id", id);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(update, par, tx, cancellationToken: ct));
        if (linhas == 0) { await tx.RollbackAsync(ct); return false; }

        await RegravarItensAsync(cnn, tx, id, t, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> InativarAsync(int id, CancellationToken ct = default)
    {
        // Decisão do dono (2026-06-18): soft-delete do cabeçalho (mantém histórico) MAS remove os itens junto
        // — tab_tabprecositens não tem status próprio, então deixá-los geraria itens "órfãos" presos a uma
        // tabela inativa. Tudo em transação.
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE tab_tabprecos SET idStatus = @inativo WHERE idTabPreco = @id",
            new { inativo = TabelaPrecoGravacao.StatusInativo, id }, tx, cancellationToken: ct));
        if (linhas > 0)
            await cnn.ExecuteAsync(new CommandDefinition(
                "DELETE FROM tab_tabprecositens WHERE idTabPreco = @id", new { id }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return linhas > 0;
    }

    public async Task<bool> CodigoExisteAsync(string codigo, int? idExcluir = null, CancellationToken ct = default)
    {
        string sql = "SELECT COUNT(*) FROM tab_tabprecos WHERE Codigo = @codigo"
            + (idExcluir.HasValue ? " AND idTabPreco <> @idExcluir" : "");
        await using var cnn = new MySqlConnection(connectionString);
        int n = await cnn.ExecuteScalarAsync<int>(new CommandDefinition(sql, new { codigo, idExcluir }, cancellationToken: ct));
        return n > 0;
    }

    public async Task<decimal> PrecoParaCorrentistaAsync(int idProduto, int idCorrentista, CancellationToken ct = default)
    {
        // idTabPreco do cliente → preço na tabela; fallback no PrecoVenda base do produto.
        const string sql = """
            SELECT COALESCE(
                (SELECT i.PrecoVenda FROM tab_tabprecositens i
                 JOIN cad_clientes c ON c.idTabPreco = i.idTabPreco
                 WHERE c.idCorrentista = @idCorrentista AND i.idProduto = @idProduto
                 LIMIT 1),
                (SELECT PrecoVenda FROM cad_produtos WHERE idProduto = @idProduto),
                0)
            """;
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.ExecuteScalarAsync<decimal>(new CommandDefinition(sql, new { idProduto, idCorrentista }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<ItemPreco>> ProdutosDaCategoriaAsync(int idCategoria, CancellationToken ct = default)
    {
        const string sql = """
            SELECT p.idProduto AS IdProduto, CAST(p.PrecoVenda AS DECIMAL(12,3)) AS PrecoVenda,
                   0 AS PrecoMinimo, 0 AS PrecoMaximo, CAST(p.CustoMedio AS DECIMAL(12,3)) AS CustoMedio,
                   COALESCE(p.CODIGO,'') AS CodigoProduto, COALESCE(p.DescrEstoque,'') AS Produto
            FROM cad_produtos p
            WHERE p.idCatProduto = @idCategoria
            ORDER BY p.DescrEstoque
            """;
        await using var cnn = new MySqlConnection(connectionString);
        var itens = await cnn.QueryAsync<ItemPreco>(new CommandDefinition(sql, new { idCategoria }, cancellationToken: ct));
        return itens.AsList();
    }

    // --- helpers ---

    private static DynamicParameters ParametrosHeader(TabelaPrecoGravacao t)
    {
        var par = new DynamicParameters();
        par.Add("Codigo", t.Codigo?.Trim() ?? "");
        par.Add("Descricao", t.Descricao?.Trim() ?? "");
        par.Add("IdCategoria", t.IdCategoria);
        par.Add("MargemVenda", t.MargemVenda);
        par.Add("MargemMinima", t.MargemMinima);
        par.Add("MargemMaxima", t.MargemMaxima);
        return par;
    }

    private static async Task RegravarItensAsync(MySqlConnection cnn, System.Data.Common.DbTransaction tx,
        int idTabPreco, TabelaPrecoGravacao t, CancellationToken ct)
    {
        await cnn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM tab_tabprecositens WHERE idTabPreco = @idTabPreco", new { idTabPreco }, tx, cancellationToken: ct));

        if (t.Itens.Count == 0) return;

        const string ins = """
            INSERT INTO tab_tabprecositens (idTabPreco, idProduto, PrecoVenda, PrecoMinimo, PrecoMaximo, CustoMedio)
            VALUES (@idTabPreco, @IdProduto, @PrecoVenda, @PrecoMinimo, @PrecoMaximo, @CustoMedio)
            """;
        var linhas = t.Itens.Select(i => new
        {
            idTabPreco,
            i.IdProduto,
            i.PrecoVenda,
            i.PrecoMinimo,
            i.PrecoMaximo,
            i.CustoMedio,
        }).ToList();
        await cnn.ExecuteAsync(new CommandDefinition(ins, linhas, tx, cancellationToken: ct));
    }
}
