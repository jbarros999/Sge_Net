using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Cheques;
using SGe.Net.Domain.Common;

namespace SGe.Net.Infrastructure.Cheques;

/// <summary>Controle de Cheques (arq_cheques) via Dapper. Datas são EPOCH (int) — convertidas yyyy-MM-dd ↔ unix.</summary>
public sealed class ChequeRepository(string connectionString) : IChequeRepository
{
    private const int FormaPagtoCheque = 2;
    private static readonly int[] StatusLiquidaveis = [11, 12, 14, 17];
    private const string IdPedidoOrigemSql = """
        COALESCE(NULLIF(ch.idPedido,0),
            (SELECT c.idPedido
             FROM arq_creceberitensparc pc
             JOIN arq_creceberitens i ON i.idCReceberItem = pc.idCReceberItem
             JOIN arq_creceber c ON c.idCReceber = i.idCReceber
             WHERE pc.idCReceberParc = ch.idCReceberParc AND pc.idCheque = ch.idCheque
             LIMIT 1),
            (SELECT c.idPedido
             FROM arq_cpagaritensparc pc
             JOIN arq_cpagaritens i ON i.idCPagarItem = pc.idCPagarItem
             JOIN arq_cpagar c ON c.idCPagar = i.idCPagar
             WHERE COALESCE(ch.idCReceberParc,0) = 0
               AND pc.idCheque = CAST(ch.idCheque AS CHAR) AND pc.idFormaPagto = 2
             LIMIT 1),
            0)
        """;

    private static readonly Dictionary<string, string> ColunasOrdenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["vencimento"] = "ch.DataVencimento",
        ["valor"] = "ch.Valor",
        ["emitente"] = "ch.Emitente",
        ["numero"] = "ch.Cheque",
        ["status"] = "ch.idStatus",
    };

    public async Task<PagedResult<ChequeListItem>> ListarAsync(ChequeFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        string coluna = ColunasOrdenacao.TryGetValue(filtro.OrdenarPor, out var col) ? col : "ch.DataVencimento";
        string direcao = filtro.Descendente ? "DESC" : "ASC";

        var clausulas = new List<string>();
        var par = new DynamicParameters();
        if (!string.IsNullOrWhiteSpace(filtro.Termo))
        {
            clausulas.Add("(ch.Cheque LIKE @termo OR ch.Emitente LIKE @termo)");
            par.Add("termo", $"%{filtro.Termo!.Trim()}%");
        }
        if (filtro.IdStatus is > 0) { clausulas.Add("ch.idStatus = @st"); par.Add("st", filtro.IdStatus); }
        string where = clausulas.Count > 0 ? "WHERE " + string.Join(" AND ", clausulas) : "";
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);
        par.Add("formaCheque", FormaPagtoCheque);

        string sql = $"""
            SELECT COUNT(*) FROM arq_cheques ch {where};
            SELECT ch.idCheque AS Id, ch.idStatus AS IdStatus,
                   CASE
                     WHEN ch.idCReceberParc > 0 AND EXISTS (
                       SELECT 1 FROM arq_creceberitensparc pc
                       JOIN arq_lancto l ON l.idCReceberPARC = pc.idCReceberParc
                       WHERE pc.idCReceberParc = ch.idCReceberParc
                         AND pc.idCheque = ch.idCheque AND pc.idFormaPagto = @formaCheque)
                       THEN 1
                     WHEN COALESCE(ch.idCReceberParc,0) = 0 AND EXISTS (
                       SELECT 1 FROM arq_cpagaritensparc pc
                       JOIN arq_lancto l ON l.idCPagarPARC = pc.idCPagarParc
                       WHERE pc.idCheque = CAST(ch.idCheque AS CHAR) AND pc.idFormaPagto = @formaCheque)
                       THEN 1
                     ELSE 0
                   END AS TemBaixaContabil,
                   CASE WHEN {IdPedidoOrigemSql} > 0
                        THEN CONCAT('Pedido #', {IdPedidoOrigemSql}) ELSE '' END AS PedidoOrigem,
                   COALESCE(ch.Cheque,'') AS NumeroCheque, COALESCE(b.Descricao,'') AS Banco,
                   COALESCE(ch.Emitente,'') AS Emitente, CAST(ch.Valor AS DECIMAL(12,3)) AS Valor,
                   COALESCE(ch.DataVencimento,0) AS DataVencimento, COALESCE(s.Descricao,'') AS StatusDescricao
            FROM arq_cheques ch
            LEFT JOIN tab_bancos b ON b.idBanco = ch.idBanco
            LEFT JOIN cad_status s ON s.idStatus = ch.idStatus
            LEFT JOIN arq_pedidos p ON p.idPedido = {IdPedidoOrigemSql}
            {where}
            ORDER BY {coluna} {direcao}, ch.idCheque {direcao}
            LIMIT @limite OFFSET @offset;
            """;
        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<ChequeListItem>()).AsList();
        return new PagedResult<ChequeListItem>(itens, total, pagina, tamanho);
    }

    public async Task<ChequeDetalhe?> ObterAsync(int id, CancellationToken ct = default)
    {
        string sql = $"""
            SELECT ch.idCheque AS Id, ch.idBanco AS IdBanco, ch.idCorrentista AS IdCorrentista, ch.idStatus AS IdStatus,
                   {IdPedidoOrigemSql} AS IdPedido,
                   CASE WHEN p.idTipo = 1 THEN 'saida'
                        WHEN p.idTipo = 2 THEN 'entrada'
                        WHEN ch.idCReceberParc > 0 THEN 'saida'
                        ELSE '' END AS TipoPedido,
                   CASE WHEN {IdPedidoOrigemSql} > 0
                        THEN CONCAT('Pedido #', {IdPedidoOrigemSql}) ELSE '' END AS PedidoOrigem,
                   COALESCE(ch.Cheque,'') AS NumeroCheque, COALESCE(ch.Agencia,'') AS Agencia, COALESCE(ch.Conta,'') AS Conta,
                   COALESCE(ch.Emitente,'') AS Emitente, CAST(ch.Valor AS DECIMAL(12,3)) AS Valor,
                   COALESCE(FROM_UNIXTIME(NULLIF(ch.DataEmissao,0),'%Y-%m-%d'),'') AS DataEmissao,
                   COALESCE(FROM_UNIXTIME(NULLIF(ch.DataVencimento,0),'%Y-%m-%d'),'') AS DataVencimento,
                   COALESCE(FROM_UNIXTIME(NULLIF(ch.DataBomPara,0),'%Y-%m-%d'),'') AS DataBomPara,
                   COALESCE(FROM_UNIXTIME(NULLIF(ch.DataDeposito,0),'%Y-%m-%d'),'') AS DataDeposito,
                   COALESCE(FROM_UNIXTIME(NULLIF(ch.DataCompensacao,0),'%Y-%m-%d'),'') AS DataCompensacao,
                   COALESCE(FROM_UNIXTIME(NULLIF(ch.DataDevolucao,0),'%Y-%m-%d'),'') AS DataDevolucao,
                   COALESCE(ch.Observacao,'') AS Observacao
            FROM arq_cheques ch
            LEFT JOIN arq_pedidos p ON p.idPedido = {IdPedidoOrigemSql}
            WHERE ch.idCheque = @id
            """;
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.QuerySingleOrDefaultAsync<ChequeDetalhe>(new CommandDefinition(sql, new { id }, cancellationToken: ct));
    }

    public async Task<int> ObterStatusLiquidadoIdAsync(CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COALESCE(MIN(idStatus),0)
            FROM cad_status
            WHERE idRotina = 75 AND UPPER(TRIM(Descricao)) = 'LIQUIDADO'
            """, cancellationToken: ct));
    }

    public async Task<int> CriarAsync(ChequeDetalhe c, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO arq_cheques (idStatus, idBanco, idCorrentista, Cheque, Agencia, Conta, Emitente, Valor,
                DataEmissao, DataVencimento, DataBomPara, DataDeposito, DataCompensacao, DataDevolucao, Observacao)
            VALUES (@IdStatus, @IdBanco, @IdCorrentista, @NumeroCheque, @Agencia, @Conta, @Emitente, @Valor,
                @DataEmissao, @DataVencimento, @DataBomPara, @DataDeposito, @DataCompensacao, @DataDevolucao, @Observacao);
            SELECT LAST_INSERT_ID();
            """;
        await using var cnn = new MySqlConnection(connectionString);
        return (int)await cnn.ExecuteScalarAsync<long>(new CommandDefinition(sql, Parametros(c), cancellationToken: ct));
    }

    public async Task<bool> AtualizarAsync(int id, ChequeDetalhe c, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE arq_cheques SET idStatus=@IdStatus, idBanco=@IdBanco, idCorrentista=@IdCorrentista, Cheque=@NumeroCheque,
                Agencia=@Agencia, Conta=@Conta, Emitente=@Emitente, Valor=@Valor, DataEmissao=@DataEmissao,
                DataVencimento=@DataVencimento, DataBomPara=@DataBomPara, DataDeposito=@DataDeposito,
                DataCompensacao=@DataCompensacao, DataDevolucao=@DataDevolucao, Observacao=@Observacao
            WHERE idCheque=@id
            """;
        var par = Parametros(c);
        par.Add("id", id);
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.ExecuteAsync(new CommandDefinition(sql, par, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<ChequeLiquidacaoFalha>> LiquidarLoteAsync(
        ChequeLiquidacaoInput liquidacao, CancellationToken ct = default)
    {
        int[] ids = liquidacao.Ids.Distinct().ToArray();
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        var cheques = (await cnn.QueryAsync<ChequeLiquidacaoRegistro>(new CommandDefinition("""
            SELECT idCheque AS Id, idStatus AS IdStatus, COALESCE(Cheque,'') AS NumeroCheque,
                   COALESCE(idCReceberParc,0) AS IdCReceberParc
            FROM arq_cheques
            WHERE idCheque IN @ids
            FOR UPDATE
            """, new { ids }, tx, cancellationToken: ct))).AsList();

        var falhas = new List<ChequeLiquidacaoFalha>();
        var encontrados = cheques.Select(c => c.Id).ToHashSet();
        foreach (int id in ids.Where(id => !encontrados.Contains(id)))
            falhas.Add(new ChequeLiquidacaoFalha(id, "não encontrado."));

        foreach (var cheque in cheques)
        {
            if (!StatusLiquidaveis.Contains(cheque.IdStatus))
            {
                string erro = cheque.IdStatus == ChequeDetalhe.StatusDescontado
                    || cheque.IdStatus == liquidacao.IdStatusLiquidado
                    ? "já está Liquidado."
                    : "o status atual não permite liquidação.";
                falhas.Add(new ChequeLiquidacaoFalha(cheque.Id, erro));
            }
        }

        if (falhas.Count > 0)
        {
            await tx.RollbackAsync(ct);
            return falhas;
        }

        var origensReceber = await cnn.QueryAsync<BaixaOrigem>(new CommandDefinition("""
            SELECT ch.idCheque AS IdCheque, pc.idTransContabil AS IdTransContabil,
                   pc.idContaDeb AS IdContaDeb, pc.idContaCred AS IdContaCred,
                   COUNT(l.idLancto) AS Lancamentos
            FROM arq_cheques ch
            JOIN arq_creceberitensparc pc
              ON pc.idCReceberParc = ch.idCReceberParc
             AND pc.idCheque = ch.idCheque
             AND pc.idFormaPagto = @formaCheque
            LEFT JOIN arq_lancto l ON l.idCReceberPARC = pc.idCReceberParc
            WHERE ch.idCheque IN @ids AND ch.idCReceberParc > 0
            GROUP BY ch.idCheque, pc.idTransContabil, pc.idContaDeb, pc.idContaCred
            """, new { ids, formaCheque = FormaPagtoCheque }, tx, cancellationToken: ct));
        var origensPagar = await cnn.QueryAsync<BaixaOrigem>(new CommandDefinition("""
            SELECT ch.idCheque AS IdCheque, pc.idTransContabil AS IdTransContabil,
                   pc.idContaDeb AS IdContaDeb, pc.idContaCred AS IdContaCred,
                   COUNT(l.idLancto) AS Lancamentos
            FROM arq_cheques ch
            JOIN arq_cpagaritensparc pc
              ON pc.idCheque = CAST(ch.idCheque AS CHAR)
             AND pc.idFormaPagto = @formaCheque
            LEFT JOIN arq_lancto l ON l.idCPagarPARC = pc.idCPagarParc
            WHERE ch.idCheque IN @ids AND COALESCE(ch.idCReceberParc,0) = 0
            GROUP BY ch.idCheque, pc.idTransContabil, pc.idContaDeb, pc.idContaCred
            """, new { ids, formaCheque = FormaPagtoCheque }, tx, cancellationToken: ct));

        var origemPorCheque = origensReceber.Concat(origensPagar)
            .GroupBy(o => o.IdCheque)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var cheque in cheques)
        {
            var origens = origemPorCheque.GetValueOrDefault(cheque.Id, []);
            if (origens.Count != 1)
            {
                falhas.Add(new ChequeLiquidacaoFalha(cheque.Id,
                    origens.Count == 0
                        ? "não possui baixa de Contas a Receber/Pagar com origem contábil."
                        : "está vinculado a mais de uma baixa financeira."));
                continue;
            }

            var origem = origens[0];
            if (origem.Lancamentos == 0)
                falhas.Add(new ChequeLiquidacaoFalha(cheque.Id, "a baixa original não possui lançamento contábil."));
            else if (origem.IdTransContabil <= 0 || origem.IdContaDeb <= 0 || origem.IdContaCred <= 0)
                falhas.Add(new ChequeLiquidacaoFalha(cheque.Id, "a baixa original está sem transação ou contas contábeis."));
        }

        if (falhas.Count > 0)
        {
            await tx.RollbackAsync(ct);
            return falhas;
        }

        int atualizados = await cnn.ExecuteAsync(new CommandDefinition("""
            UPDATE arq_cheques
            SET idStatus = @descontado, DataCompensacao = @data
            WHERE idCheque IN @ids AND idStatus IN @statusLiquidaveis
            """, new
        {
            descontado = liquidacao.IdStatusLiquidado,
            data = liquidacao.DataCompensacao,
            ids,
            statusLiquidaveis = StatusLiquidaveis,
        }, tx, cancellationToken: ct));

        if (atualizados != ids.Length)
        {
            await tx.RollbackAsync(ct);
            return ids.Select(id => new ChequeLiquidacaoFalha(
                id, "o registro mudou durante a liquidação; atualize a lista e tente novamente.")).ToList();
        }

        await tx.CommitAsync(ct);
        return [];
    }

    // Data-only → epoch da meia-noite LOCAL (mesmo fuso do FROM_UNIXTIME do MySQL) p/ round-trip sem shift de 1 dia.
    private static long? Epoch(string? data) => string.IsNullOrWhiteSpace(data)
        ? null
        : new DateTimeOffset(DateTime.SpecifyKind(DateTime.Parse(data), DateTimeKind.Local)).ToUnixTimeSeconds();

    private static DynamicParameters Parametros(ChequeDetalhe c)
    {
        var par = new DynamicParameters();
        par.Add("IdStatus", c.IdStatus > 0 ? c.IdStatus : ChequeDetalhe.StatusPendente);
        par.Add("IdBanco", c.IdBanco);
        par.Add("IdCorrentista", c.IdCorrentista);
        par.Add("NumeroCheque", c.NumeroCheque?.Trim() ?? "");
        par.Add("Agencia", c.Agencia?.Trim() ?? "");
        par.Add("Conta", c.Conta?.Trim() ?? "");
        par.Add("Emitente", c.Emitente?.Trim() ?? "");
        par.Add("Valor", c.Valor);
        par.Add("DataEmissao", Epoch(c.DataEmissao));
        par.Add("DataVencimento", Epoch(c.DataVencimento));
        par.Add("DataBomPara", Epoch(c.DataBomPara));
        par.Add("DataDeposito", Epoch(c.DataDeposito));
        par.Add("DataCompensacao", Epoch(c.DataCompensacao));
        par.Add("DataDevolucao", Epoch(c.DataDevolucao));
        par.Add("Observacao", c.Observacao ?? "");
        return par;
    }

    private sealed record ChequeLiquidacaoRegistro(int Id, int IdStatus, string NumeroCheque, int IdCReceberParc);
    private sealed record BaixaOrigem(int IdCheque, int IdTransContabil, int IdContaDeb, int IdContaCred, int Lancamentos);
}
