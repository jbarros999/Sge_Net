using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Producao;

namespace SGe.Net.Infrastructure.Producao;

/// <summary>
/// Acesso a arq_composicao + arq_composicaoitens (BOM/receita) via Dapper. Master-detail no padrão
/// do legado (framework Ficha/Lista, rotina 123): upsert do header + DELETE-tudo e reinsert dos itens.
/// arq_composicao não tem status → exclusão é física.
/// </summary>
public sealed class ComposicaoRepository(string connectionString) : IComposicaoRepository
{
    private static readonly Dictionary<string, string> ColunasOrdenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["produto"] = "p.DescrEstoque",
        ["codigo"] = "p.CODIGO",
        ["id"] = "c.idComposicao",
    };

    public async Task<PagedResult<ComposicaoListItem>> ListarAsync(ComposicaoFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        string coluna = ColunasOrdenacao.TryGetValue(filtro.OrdenarPor, out var col) ? col : "p.DescrEstoque";
        string direcao = filtro.Descendente ? "DESC" : "ASC";

        bool temTermo = !string.IsNullOrWhiteSpace(filtro.Termo);
        string where = temTermo ? "WHERE p.DescrEstoque LIKE @termo OR p.CODIGO LIKE @termo" : "";

        var par = new DynamicParameters();
        if (temTermo) par.Add("termo", $"%{filtro.Termo!.Trim()}%");
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string sql = $"""
            SELECT COUNT(*) FROM arq_composicao c LEFT JOIN cad_produtos p ON p.idProduto = c.idProduto {where};
            SELECT c.idComposicao AS Id, c.idProduto AS IdProduto,
                   COALESCE(p.CODIGO,'') AS CodigoProduto, COALESCE(p.DescrEstoque,'') AS Produto,
                   (SELECT COUNT(*) FROM arq_composicaoitens i WHERE i.idComposicao = c.idComposicao) AS QtdItens
            FROM arq_composicao c
            LEFT JOIN cad_produtos p ON p.idProduto = c.idProduto
            {where}
            ORDER BY {coluna} {direcao}, c.idComposicao {direcao}
            LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<ComposicaoListItem>()).AsList();
        return new PagedResult<ComposicaoListItem>(itens, total, pagina, tamanho);
    }

    public async Task<ComposicaoDetalhe?> ObterAsync(int id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT c.idComposicao AS Id, c.idProduto AS IdProduto,
                   COALESCE(p.CODIGO,'') AS CodigoProduto, COALESCE(p.DescrEstoque,'') AS Produto
            FROM arq_composicao c
            LEFT JOIN cad_produtos p ON p.idProduto = c.idProduto
            WHERE c.idComposicao = @id;

            SELECT i.idProduto AS IdProduto, CAST(i.Peso AS DECIMAL(12,3)) AS Peso,
                   COALESCE(p.CODIGO,'') AS CodigoProduto, COALESCE(p.DescrEstoque,'') AS Produto,
                   (p.MateriaPrima = 'S') AS MateriaPrima
            FROM arq_composicaoitens i
            LEFT JOIN cad_produtos p ON p.idProduto = i.idProduto
            WHERE i.idComposicao = @id
            ORDER BY i.IdComposicaoItem;
            """;
        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, new { id }, cancellationToken: ct));

        ComposicaoDetalhe? mestre = await multi.ReadSingleOrDefaultAsync<ComposicaoDetalhe>();
        if (mestre is null) return null;
        var itens = (await multi.ReadAsync<ItemComposicao>()).AsList();
        return mestre with { Itens = itens };
    }

    public async Task<int> CriarAsync(ComposicaoGravacao c, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        long id = await cnn.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO arq_composicao (idProduto) VALUES (@IdProduto); SELECT LAST_INSERT_ID();",
            new { c.IdProduto }, tx, cancellationToken: ct));

        await RegravarItensAsync(cnn, tx, (int)id, c, ct);
        await tx.CommitAsync(ct);
        return (int)id;
    }

    public async Task<bool> AtualizarAsync(int id, ComposicaoGravacao c, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE arq_composicao SET idProduto = @IdProduto WHERE idComposicao = @id",
            new { c.IdProduto, id }, tx, cancellationToken: ct));
        if (linhas == 0) { await tx.RollbackAsync(ct); return false; }

        await RegravarItensAsync(cnn, tx, id, c, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> ExcluirAsync(int id, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);
        await cnn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM arq_composicaoitens WHERE idComposicao = @id", new { id }, tx, cancellationToken: ct));
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM arq_composicao WHERE idComposicao = @id", new { id }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return linhas > 0;
    }

    public async Task<bool> ProdutoJaTemComposicaoAsync(int idProduto, int? idExcluir = null, CancellationToken ct = default)
    {
        string sql = "SELECT COUNT(*) FROM arq_composicao WHERE idProduto = @idProduto"
            + (idExcluir.HasValue ? " AND idComposicao <> @idExcluir" : "");
        await using var cnn = new MySqlConnection(connectionString);
        int n = await cnn.ExecuteScalarAsync<int>(new CommandDefinition(sql, new { idProduto, idExcluir }, cancellationToken: ct));
        return n > 0;
    }

    /// <summary>DELETE-tudo-da-composição + reinsert dos itens (paridade com o funSave do framework).</summary>
    private static async Task RegravarItensAsync(MySqlConnection cnn, System.Data.Common.DbTransaction tx,
        int idComposicao, ComposicaoGravacao c, CancellationToken ct)
    {
        await cnn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM arq_composicaoitens WHERE idComposicao = @idComposicao", new { idComposicao }, tx, cancellationToken: ct));

        if (c.Itens.Count == 0) return;

        const string ins = """
            INSERT INTO arq_composicaoitens (idComposicao, idProduto, Peso)
            VALUES (@idComposicao, @IdProduto, @Peso)
            """;
        var linhas = c.Itens.Select(i => new { idComposicao, i.IdProduto, i.Peso }).ToList();
        await cnn.ExecuteAsync(new CommandDefinition(ins, linhas, tx, cancellationToken: ct));
    }
}
