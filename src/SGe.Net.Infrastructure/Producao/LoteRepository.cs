using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Producao;

namespace SGe.Net.Infrastructure.Producao;

/// <summary>
/// Acesso a arq_loterecto + arq_loterectoitens (recebimento de matéria-prima) via Dapper. Master-detail
/// fiel ao clsLoteRecto.funSave: upsert do header + DELETE-tudo e reinsert dos itens; ValorTotal do header =
/// soma dos itens; status auto pela flag cad_produtos.MateriaPrima (MP → 220 Aberto; senão 221 Baixado).
/// QtdeProducao/QtdeSaida nascem zeradas (consumidas depois pela Baixa de Produção).
/// </summary>
public sealed class LoteRepository(string connectionString) : ILoteRepository
{
    private static readonly Dictionary<string, string> ColunasOrdenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["data"] = "lt.DataRecto",
        ["numero"] = "lt.LoteNumero",
        ["produtor"] = "c.RazaoSocial",
        ["valor"] = "lt.ValorTotal",
    };

    public async Task<PagedResult<LoteResumoItem>> ListarResumoAsync(LoteFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        bool temTermo = !string.IsNullOrWhiteSpace(filtro.Termo);
        // No resumo a busca é por número de lote (o agrupador). Ordenação fixa por número desc.
        string having = temTermo ? "WHERE lt.LoteNumero LIKE @termo" : "";

        var par = new DynamicParameters();
        if (temTermo) par.Add("termo", $"%{filtro.Termo!.Trim()}%");
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string direcao = filtro.Descendente ? "DESC" : "ASC";
        string sql = $"""
            SELECT COUNT(*) FROM (SELECT 1 FROM arq_loterecto lt {having} GROUP BY lt.LoteNumero) g;
            SELECT lt.LoteNumero AS LoteNumero, COUNT(*) AS QtdEntregas,
                   CAST(SUM(lt.ValorTotal) AS DECIMAL(14,2)) AS ValorTotal,
                   COALESCE(UNIX_TIMESTAMP(MIN(lt.DataColheita)),0) AS DataInicio,
                   COALESCE(UNIX_TIMESTAMP(MAX(lt.DataColheita)),0) AS DataFim,
                   SUM(lt.idStatus = 220) AS QtdAbertos
            FROM arq_loterecto lt
            {having}
            GROUP BY lt.LoteNumero
            ORDER BY lt.LoteNumero {direcao}
            LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<LoteResumoItem>()).AsList();
        return new PagedResult<LoteResumoItem>(itens, total, pagina, tamanho);
    }

    public async Task<PagedResult<LoteListItem>> ListarAsync(LoteFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        string coluna = ColunasOrdenacao.TryGetValue(filtro.OrdenarPor, out var col) ? col : "lt.DataRecto";
        string direcao = filtro.Descendente ? "DESC" : "ASC";

        var clausulas = new List<string>();
        var par = new DynamicParameters();
        if (!string.IsNullOrWhiteSpace(filtro.Termo))
        {
            clausulas.Add("(lt.LoteNumero LIKE @termo OR c.RazaoSocial LIKE @termo)");
            par.Add("termo", $"%{filtro.Termo!.Trim()}%");
        }
        if (filtro.LoteNumero.HasValue)
        {
            clausulas.Add("lt.LoteNumero = @numero");
            par.Add("numero", filtro.LoteNumero.Value);
        }
        string where = clausulas.Count > 0 ? "WHERE " + string.Join(" AND ", clausulas) : "";

        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string sql = $"""
            SELECT COUNT(*) FROM arq_loterecto lt LEFT JOIN cad_correntistas c ON c.idCorrentista = lt.idCorrentista {where};
            SELECT lt.IdLoteRecto AS Id, lt.LoteNumero AS LoteNumero, COALESCE(c.RazaoSocial,'') AS Produtor,
                   COALESCE(UNIX_TIMESTAMP(lt.DataRecto),0) AS DataRecto, COALESCE(UNIX_TIMESTAMP(lt.DataColheita),0) AS DataColheita,
                   CAST(lt.ValorTotal AS DECIMAL(12,2)) AS ValorTotal,
                   COALESCE(s.Descricao,'') AS StatusDescricao, (lt.idStatus = 220) AS Aberto
            FROM arq_loterecto lt
            LEFT JOIN cad_correntistas c ON c.idCorrentista = lt.idCorrentista
            LEFT JOIN cad_status s ON s.idStatus = lt.idStatus
            {where}
            ORDER BY {coluna} {direcao}, lt.IdLoteRecto {direcao}
            LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<LoteListItem>()).AsList();
        return new PagedResult<LoteListItem>(itens, total, pagina, tamanho);
    }

    public async Task<LoteDetalhe?> ObterAsync(int id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT lt.IdLoteRecto AS Id, lt.idCorrentista AS IdCorrentista, COALESCE(c.RazaoSocial,'') AS Produtor,
                   lt.idStatus AS IdStatus, lt.LoteNumero AS LoteNumero,
                   COALESCE(DATE_FORMAT(lt.DataRecto,'%Y-%m-%d'),'') AS DataRecto,
                   COALESCE(DATE_FORMAT(lt.DataColheita,'%Y-%m-%d'),'') AS DataColheita,
                   COALESCE(DATE_FORMAT(lt.DataBaixa,'%Y-%m-%d'),'') AS DataBaixa,
                   CAST(lt.ValorTotal AS DECIMAL(12,2)) AS ValorTotal, CAST(lt.ValorPerdas AS DECIMAL(12,2)) AS ValorPerdas,
                   COALESCE(lt.Observacao,'') AS Observacao
            FROM arq_loterecto lt
            LEFT JOIN cad_correntistas c ON c.idCorrentista = lt.idCorrentista
            WHERE lt.IdLoteRecto = @id;

            SELECT i.idProduto AS IdProduto, i.idUnidade AS IdUnidade,
                   CAST(i.QtdeRecebida AS DECIMAL(12,3)) AS QtdeRecebida, CAST(i.PesoRecebido AS DECIMAL(12,3)) AS PesoRecebido,
                   CAST(i.ValorUnitario AS DECIMAL(12,2)) AS ValorUnitario, CAST(i.ValorTotal AS DECIMAL(12,2)) AS ValorTotal,
                   CAST(i.QtdePerda AS DECIMAL(12,3)) AS QtdePerda, CAST(i.PesoPerda AS DECIMAL(12,3)) AS PesoPerda,
                   COALESCE(p.CODIGO,'') AS CodigoProduto, COALESCE(p.DescrEstoque,'') AS Produto,
                   (p.MateriaPrima = 'S') AS MateriaPrima
            FROM arq_loterectoitens i
            LEFT JOIN cad_produtos p ON p.idProduto = i.idProduto
            WHERE i.idLoteRecto = @id
            ORDER BY i.IdLoteRectoItem;
            """;
        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, new { id }, cancellationToken: ct));

        LoteDetalhe? mestre = await multi.ReadSingleOrDefaultAsync<LoteDetalhe>();
        if (mestre is null) return null;
        var itens = (await multi.ReadAsync<ItemLote>()).AsList();
        return mestre with { Itens = itens };
    }

    public async Task<int> CriarAsync(LoteGravacao l, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        const string insert = """
            INSERT INTO arq_loterecto
                (idCorrentista, idStatus, LoteNumero, DataRecto, DataColheita, ValorTotal, ValorPerdas, Observacao)
            VALUES
                (@IdCorrentista, @StatusAberto, @LoteNumero, @DataRecto, @DataColheita, 0, @ValorPerdas, @Observacao);
            SELECT LAST_INSERT_ID();
            """;
        var par = ParametrosHeader(l);
        long id = await cnn.ExecuteScalarAsync<long>(new CommandDefinition(insert, par, tx, cancellationToken: ct));

        await RegravarItensAsync(cnn, tx, (int)id, l, ct);
        await ConsolidarHeaderAsync(cnn, tx, (int)id, ct);
        await tx.CommitAsync(ct);
        return (int)id;
    }

    public async Task<bool> AtualizarAsync(int id, LoteGravacao l, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        const string update = """
            UPDATE arq_loterecto SET
                idCorrentista = @IdCorrentista, LoteNumero = @LoteNumero, DataRecto = @DataRecto,
                DataColheita = @DataColheita, ValorPerdas = @ValorPerdas, Observacao = @Observacao
            WHERE IdLoteRecto = @id
            """;
        var par = ParametrosHeader(l);
        par.Add("id", id);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(update, par, tx, cancellationToken: ct));
        if (linhas == 0) { await tx.RollbackAsync(ct); return false; }

        await RegravarItensAsync(cnn, tx, id, l, ct);
        await ConsolidarHeaderAsync(cnn, tx, id, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> CancelarAsync(int id, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE arq_loterecto SET idStatus = @cancelado WHERE IdLoteRecto = @id",
            new { cancelado = LoteGravacao.StatusCancelado, id }, cancellationToken: ct));
        return linhas > 0;
    }

    // --- helpers ---

    private static DynamicParameters ParametrosHeader(LoteGravacao l)
    {
        var par = new DynamicParameters();
        par.Add("IdCorrentista", l.IdCorrentista);
        par.Add("LoteNumero", l.LoteNumero);
        par.Add("DataRecto", string.IsNullOrWhiteSpace(l.DataRecto) ? null : l.DataRecto);
        par.Add("DataColheita", string.IsNullOrWhiteSpace(l.DataColheita) ? null : l.DataColheita);
        par.Add("ValorPerdas", l.ValorPerdas);
        par.Add("Observacao", l.Observacao ?? "");
        par.Add("StatusAberto", LoteGravacao.StatusAberto);
        return par;
    }

    /// <summary>DELETE-tudo + reinsert dos itens (paridade com o funSave). QtdeProducao/QtdeSaida = 0.</summary>
    private static async Task RegravarItensAsync(MySqlConnection cnn, System.Data.Common.DbTransaction tx,
        int idLoteRecto, LoteGravacao l, CancellationToken ct)
    {
        await cnn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM arq_loterectoitens WHERE idLoteRecto = @idLoteRecto", new { idLoteRecto }, tx, cancellationToken: ct));

        if (l.Itens.Count == 0) return;

        const string ins = """
            INSERT INTO arq_loterectoitens
                (idLoteRecto, idProduto, idUnidade, QtdeRecebida, PesoRecebido, ValorUnitario, ValorTotal,
                 QtdeProducao, QtdeSaida, QtdePerda, PesoPerda, idStatus)
            VALUES
                (@idLoteRecto, @IdProduto, @IdUnidade, @QtdeRecebida, @PesoRecebido, @ValorUnitario, @ValorTotal,
                 0, 0, @QtdePerda, @PesoPerda, 0)
            """;
        var linhas = l.Itens.Select(i => new
        {
            idLoteRecto,
            i.IdProduto,
            i.IdUnidade,
            i.QtdeRecebida,
            i.PesoRecebido,
            i.ValorUnitario,
            ValorTotal = i.ValorTotal != 0 ? i.ValorTotal : i.QtdeRecebida * i.ValorUnitario,
            i.QtdePerda,
            i.PesoPerda,
        }).ToList();
        await cnn.ExecuteAsync(new CommandDefinition(ins, linhas, tx, cancellationToken: ct));
    }

    /// <summary>
    /// ValorTotal do header = soma dos itens; status = 220 Aberto se houver MP (lote alimenta produção),
    /// senão 221 Baixado (paridade com o IIf(MateriaPrima) do funSave). Cancelado (222) não é tocado aqui.
    /// </summary>
    private static async Task ConsolidarHeaderAsync(MySqlConnection cnn, System.Data.Common.DbTransaction tx,
        int idLoteRecto, CancellationToken ct)
    {
        await cnn.ExecuteAsync(new CommandDefinition("""
            UPDATE arq_loterecto lt SET
                lt.ValorTotal = COALESCE((SELECT SUM(i.ValorTotal) FROM arq_loterectoitens i WHERE i.idLoteRecto = lt.IdLoteRecto), 0),
                lt.idStatus = CASE WHEN EXISTS (
                        SELECT 1 FROM arq_loterectoitens i
                        JOIN cad_produtos p ON p.idProduto = i.idProduto
                        WHERE i.idLoteRecto = lt.IdLoteRecto AND p.MateriaPrima = 'S')
                    THEN @aberto ELSE @baixado END
            WHERE lt.IdLoteRecto = @idLoteRecto AND lt.idStatus <> @cancelado
            """, new
        {
            idLoteRecto,
            aberto = LoteGravacao.StatusAberto,
            baixado = LoteGravacao.StatusBaixado,
            cancelado = LoteGravacao.StatusCancelado,
        }, tx, cancellationToken: ct));
    }
}
