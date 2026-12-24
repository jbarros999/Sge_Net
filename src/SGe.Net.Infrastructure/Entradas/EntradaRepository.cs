using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Entradas;

namespace SGe.Net.Infrastructure.Entradas;

/// <summary>
/// NF de Fornecedor (arq_entradas + itens + venctos) via Dapper. Master-detail (DELETE+reinsert). O Confirmar
/// dá ENTRADA no estoque com recálculo de CUSTO MÉDIO ponderado e grava arq_estoque (fiel ao funGravaEstoque
/// do clsNotaFiscalFornec). "Confirmada" = DataFaturamento &gt; 0; cancelar = idStatus 2 (+ estorno se confirmada).
/// </summary>
public sealed class EntradaRepository(string connectionString) : IEntradaRepository
{
    private const int IdNaturezaEstoque = 524; // entrada de estoque (mesma natureza usada na produção)

    private static readonly Dictionary<string, string> ColunasOrdenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["data"] = "e.DataPedido",
        ["docto"] = "e.Docto",
        ["total"] = "e.TotalPedido",
        ["fornecedor"] = "c.RazaoSocial",
        ["status"] = "s.Descricao",
    };

    public async Task<PagedResult<EntradaListItem>> ListarAsync(EntradaFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        string coluna = ColunasOrdenacao.TryGetValue(filtro.OrdenarPor, out var col) ? col : "e.DataPedido";
        string direcao = filtro.Descendente ? "DESC" : "ASC";
        bool temTermo = !string.IsNullOrWhiteSpace(filtro.Termo);
        string where = temTermo ? "WHERE c.RazaoSocial LIKE @termo OR e.Docto LIKE @termo" : "";

        var par = new DynamicParameters();
        if (temTermo) par.Add("termo", $"%{filtro.Termo!.Trim()}%");
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string sql = $"""
            SELECT COUNT(*) FROM arq_entradas e
            LEFT JOIN cad_fornecedores f ON f.idFornecedor = e.idFornecedor
            LEFT JOIN cad_correntistas c ON c.idCorrentista = f.idCorrentista {where};
            SELECT e.idEntrada AS Id, COALESCE(c.RazaoSocial,'') AS Fornecedor, CAST(e.Docto AS DECIMAL(9,3)) AS Docto,
                   COALESCE(e.DataPedido,0) AS Data, CAST(e.TotalPedido AS DECIMAL(12,3)) AS TotalPedido,
                   (e.DataFaturamento > 0) AS Confirmada, (e.idStatus = 1) AS Ativa,
                   COALESCE(s.Descricao,'') AS StatusDescricao
            FROM arq_entradas e
            LEFT JOIN cad_fornecedores f ON f.idFornecedor = e.idFornecedor
            LEFT JOIN cad_correntistas c ON c.idCorrentista = f.idCorrentista
            LEFT JOIN cad_status s ON s.idStatus = e.idStatus
            {where}
            ORDER BY {coluna} {direcao}, e.idEntrada {direcao}
            LIMIT @limite OFFSET @offset;
            """;
        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<EntradaListItem>()).AsList();
        return new PagedResult<EntradaListItem>(itens, total, pagina, tamanho);
    }

    public async Task<EntradaDetalhe?> ObterAsync(int id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT e.idEntrada AS Id, e.idFornecedor AS IdFornecedor, COALESCE(c.RazaoSocial,'') AS Fornecedor,
                   e.idNatureza AS IdNatureza, e.idTransp AS IdTransp, e.idFormaPagto AS IdFormaPagto,
                   CAST(e.Docto AS DECIMAL(9,3)) AS Docto,
                   COALESCE(FROM_UNIXTIME(NULLIF(e.DataPedido,0), '%Y-%m-%d'),'') AS DataPedido, COALESCE(e.PrazoPagto,'') AS PrazoPagto,
                   CAST(e.Frete AS DECIMAL(9,3)) AS Frete, CAST(e.Seguro AS DECIMAL(9,3)) AS Seguro,
                   CAST(e.Despesas AS DECIMAL(9,3)) AS Despesas, CAST(e.Desconto AS DECIMAL(9,3)) AS Desconto,
                   CAST(e.IPIValor AS DECIMAL(9,3)) AS IpiValor, CAST(e.TotalProduto AS DECIMAL(12,3)) AS TotalProduto,
                   CAST(e.TotalPedido AS DECIMAL(12,3)) AS TotalPedido, COALESCE(e.Observacao,'') AS Observacao,
                   e.idStatus AS IdStatus, (e.DataFaturamento > 0) AS Confirmada
            FROM arq_entradas e
            LEFT JOIN cad_fornecedores f ON f.idFornecedor = e.idFornecedor
            LEFT JOIN cad_correntistas c ON c.idCorrentista = f.idCorrentista
            WHERE e.idEntrada = @id;

            SELECT i.idProduto AS IdProduto, i.idUnidade AS IdUnidade, COALESCE(i.DescrNotaFiscal,'') AS DescrNotaFiscal,
                   CAST(i.Quantidade AS DECIMAL(12,3)) AS Quantidade, CAST(i.PrecoUnitario AS DECIMAL(12,3)) AS PrecoUnitario,
                   CAST(i.Desconto AS DECIMAL(12,3)) AS Desconto, CAST(i.TotalProduto AS DECIMAL(12,3)) AS TotalProduto,
                   CAST(i.ICMSAliquota AS DECIMAL(9,3)) AS IcmsAliquota, CAST(i.ICMSBaseCalc AS DECIMAL(12,3)) AS IcmsBaseCalc,
                   CAST(i.ICMSValor AS DECIMAL(12,3)) AS IcmsValor, COALESCE(p.CODIGO,'') AS CodigoProduto, COALESCE(p.DescrEstoque,'') AS Produto
            FROM arq_entradasitens i LEFT JOIN cad_produtos p ON p.idProduto = i.idProduto
            WHERE i.idEntrada = @id ORDER BY i.idEntradaItem;

            SELECT v.Parcela AS Parcela, COALESCE(FROM_UNIXTIME(NULLIF(v.DataVencto,0),'%Y-%m-%d'),'') AS DataVencto, CAST(v.Valor AS DECIMAL(12,2)) AS Valor
            FROM arq_entradasvenctos v WHERE v.idEntrada = @id ORDER BY v.Parcela;
            """;
        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, new { id }, cancellationToken: ct));
        EntradaDetalhe? mestre = await multi.ReadSingleOrDefaultAsync<EntradaDetalhe>();
        if (mestre is null) return null;
        var itens = (await multi.ReadAsync<ItemEntrada>()).AsList();
        var venctos = (await multi.ReadAsync<VencimentoEntrada>()).AsList();
        return mestre with { Itens = itens, Vencimentos = venctos };
    }

    public async Task<int> CriarAsync(EntradaGravacao e, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        const string insert = """
            INSERT INTO arq_entradas
                (idGUID, idStatus, idEmpresa, idFornecedor, idNatureza, idVendedor, idUnidade, idFormaPagto, idTransp,
                 PrazoPagto, Desconto, IPIValor, Frete, Seguro, Despesas, TotalProduto, TotalPedido, Observacao, DataPedido, Docto)
            VALUES
                (UUID(), @ativa, 0, @IdFornecedor, @IdNatureza, 0, 0, @IdFormaPagto, @IdTransp,
                 @PrazoPagto, @Desconto, @IpiValor, @Frete, @Seguro, @Despesas, 0, 0, @Observacao, @DataPedido, @Docto);
            SELECT LAST_INSERT_ID();
            """;
        var par = ParametrosHeader(e);
        par.Add("ativa", EntradaGravacao.StatusAtiva);
        long id = await cnn.ExecuteScalarAsync<long>(new CommandDefinition(insert, par, tx, cancellationToken: ct));

        await RegravarFilhosAsync(cnn, tx, (int)id, e, ct);
        await ConsolidarTotaisAsync(cnn, tx, (int)id, e, ct);
        await tx.CommitAsync(ct);
        return (int)id;
    }

    public async Task<bool> AtualizarAsync(int id, EntradaGravacao e, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        const string update = """
            UPDATE arq_entradas SET idFornecedor=@IdFornecedor, idNatureza=@IdNatureza, idFormaPagto=@IdFormaPagto,
                idTransp=@IdTransp, PrazoPagto=@PrazoPagto, Desconto=@Desconto, IPIValor=@IpiValor, Frete=@Frete,
                Seguro=@Seguro, Despesas=@Despesas, Observacao=@Observacao, DataPedido=@DataPedido, Docto=@Docto,
                DataAtualizacao=UNIX_TIMESTAMP()
            WHERE idEntrada=@id AND DataFaturamento = 0
            """;
        var par = ParametrosHeader(e);
        par.Add("id", id);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(update, par, tx, cancellationToken: ct));
        if (linhas == 0) { await tx.RollbackAsync(ct); return false; } // não existe ou já confirmada

        await RegravarFilhosAsync(cnn, tx, id, e, ct);
        await ConsolidarTotaisAsync(cnn, tx, id, e, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> CancelarAsync(int id, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        string doc = $"NF-Forn {id}";
        // Estorno do estoque se já confirmada: reverte QuantEstoque pelo que entrou e apaga as linhas.
        await cnn.ExecuteAsync(new CommandDefinition("""
            UPDATE cad_produtos cp
            JOIN (SELECT idProduto, SUM(Entrada - Saida) net FROM arq_estoque WHERE Documento = @doc GROUP BY idProduto) m
              ON m.idProduto = cp.idProduto
            SET cp.QuantEstoque = cp.QuantEstoque - m.net
            """, new { doc }, tx, cancellationToken: ct));
        await cnn.ExecuteAsync(new CommandDefinition("DELETE FROM arq_estoque WHERE Documento = @doc", new { doc }, tx, cancellationToken: ct));

        int n = await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE arq_entradas SET idStatus = @inativa, DataFaturamento = 0 WHERE idEntrada = @id",
            new { inativa = EntradaGravacao.StatusInativa, id }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return n > 0;
    }

    public async Task<bool> ConfirmarAsync(int id, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        // Idempotência: só confirma se ainda não faturada.
        long jaFat = await cnn.ExecuteScalarAsync<long>(new CommandDefinition(
            "SELECT COALESCE(DataFaturamento,0) FROM arq_entradas WHERE idEntrada = @id", new { id }, tx, cancellationToken: ct));
        if (jaFat > 0) { await tx.RollbackAsync(ct); return true; }

        var itens = (await cnn.QueryAsync(new CommandDefinition(
            "SELECT idProduto, idUnidade AS IdUnidade, CAST(Quantidade AS DECIMAL(12,3)) AS Quantidade, CAST(PrecoUnitario AS DECIMAL(12,3)) AS PrecoUnitario FROM arq_entradasitens WHERE idEntrada = @id",
            new { id }, tx, cancellationToken: ct))).ToList();

        long agora = DateTimeOffset.Now.ToUnixTimeSeconds();
        string doc = $"NF-Forn {id}";
        foreach (var it in itens)
        {
            int idProduto = Convert.ToInt32(it.idProduto);
            decimal qtd = Convert.ToDecimal(it.Quantidade);
            decimal preco = Convert.ToDecimal(it.PrecoUnitario);
            if (qtd <= 0) continue;

            var prod = await cnn.QuerySingleOrDefaultAsync(new CommandDefinition(
                "SELECT CAST(QuantEstoque AS DECIMAL(14,3)) AS Saldo, CAST(CustoMedio AS DECIMAL(14,3)) AS Custo FROM cad_produtos WHERE idProduto = @idProduto",
                new { idProduto }, tx, cancellationToken: ct));
            decimal saldoAnt = prod is null ? 0 : Convert.ToDecimal(prod.Saldo);
            decimal custoAnt = prod is null ? 0 : Convert.ToDecimal(prod.Custo);
            decimal saldoAtual = saldoAnt + qtd;
            // Custo médio ponderado (fiel ao funGravaEstoque): (saldo×custoAnt + qtd×preço) / novoSaldo.
            decimal custoMedio = saldoAtual > 0 ? (saldoAnt * custoAnt + qtd * preco) / saldoAtual : preco;

            await cnn.ExecuteAsync(new CommandDefinition("""
                INSERT INTO arq_estoque (idGUID, idProduto, idUnidade, idNatureza, Documento, Data,
                    SaldoAnterior, Entrada, Saida, SaldoAtual, CustoMedio, PrecoCusto, Unidade, Justificativa)
                VALUES (UUID(), @idProduto, @un, @nat, @doc, @data, @ant, @ent, 0, @atual, @custo, @preco, '',
                    'ENTRADA VIA NF DE FORNECEDOR')
                """, new
            {
                idProduto,
                un = Convert.ToInt32(it.IdUnidade),
                nat = IdNaturezaEstoque,
                doc,
                data = agora,
                ant = saldoAnt,
                ent = qtd,
                atual = saldoAtual,
                custo = custoMedio,
                preco,
            }, tx, cancellationToken: ct));

            await cnn.ExecuteAsync(new CommandDefinition(
                "UPDATE cad_produtos SET QuantEstoque = @atual, CustoMedio = @custo, PrecoCusto = @preco WHERE idProduto = @idProduto",
                new { atual = saldoAtual, custo = custoMedio, preco, idProduto }, tx, cancellationToken: ct));
        }

        int n = await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE arq_entradas SET DataFaturamento = @agora WHERE idEntrada = @id", new { agora, id }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return n > 0;
    }

    // --- helpers ---

    private static DynamicParameters ParametrosHeader(EntradaGravacao e)
    {
        var par = new DynamicParameters();
        par.Add("IdFornecedor", e.IdFornecedor);
        par.Add("IdNatureza", e.IdNatureza);
        par.Add("IdTransp", e.IdTransp);
        par.Add("IdFormaPagto", e.IdFormaPagto);
        par.Add("PrazoPagto", e.PrazoPagto ?? "");
        par.Add("Desconto", e.Desconto);
        par.Add("IpiValor", e.IpiValor);
        par.Add("Frete", e.Frete);
        par.Add("Seguro", e.Seguro);
        par.Add("Despesas", e.Despesas);
        par.Add("Observacao", e.Observacao ?? "");
        par.Add("Docto", e.Docto);
        par.Add("DataPedido", string.IsNullOrWhiteSpace(e.DataPedido)
            ? DateTimeOffset.Now.ToUnixTimeSeconds()
            : new DateTimeOffset(DateTime.SpecifyKind(DateTime.Parse(e.DataPedido), DateTimeKind.Local)).ToUnixTimeSeconds());
        return par;
    }

    private static async Task RegravarFilhosAsync(MySqlConnection cnn, System.Data.Common.DbTransaction tx,
        int idEntrada, EntradaGravacao e, CancellationToken ct)
    {
        await cnn.ExecuteAsync(new CommandDefinition("DELETE FROM arq_entradasitens WHERE idEntrada = @idEntrada", new { idEntrada }, tx, cancellationToken: ct));
        await cnn.ExecuteAsync(new CommandDefinition("DELETE FROM arq_entradasvenctos WHERE idEntrada = @idEntrada", new { idEntrada }, tx, cancellationToken: ct));

        if (e.Itens.Count > 0)
        {
            const string ins = """
                INSERT INTO arq_entradasitens (idEntrada, idProduto, idUnidade, DescrNotaFiscal, Quantidade, PrecoUnitario,
                    Desconto, TotalProduto, ICMSAliquota, ICMSBaseCalc, ICMSValor)
                VALUES (@idEntrada, @IdProduto, @IdUnidade, @DescrNotaFiscal, @Quantidade, @PrecoUnitario,
                    @Desconto, @TotalProduto, @IcmsAliquota, @IcmsBaseCalc, @IcmsValor)
                """;
            var linhas = e.Itens.Select(i =>
            {
                decimal total = i.Quantidade * i.PrecoUnitario - i.Desconto;
                decimal icmsBase = total;
                decimal icmsValor = icmsBase * i.IcmsAliquota / 100m;
                return new
                {
                    idEntrada,
                    i.IdProduto,
                    i.IdUnidade,
                    DescrNotaFiscal = i.DescrNotaFiscal ?? "",
                    i.Quantidade,
                    i.PrecoUnitario,
                    i.Desconto,
                    TotalProduto = total,
                    i.IcmsAliquota,
                    IcmsBaseCalc = icmsBase,
                    IcmsValor = icmsValor,
                };
            }).ToList();
            await cnn.ExecuteAsync(new CommandDefinition(ins, linhas, tx, cancellationToken: ct));
        }

        if (e.Vencimentos.Count > 0)
        {
            const string insV = """
                INSERT INTO arq_entradasvenctos (idEntrada, DataVencto, Percentual, Valor, Parcela)
                VALUES (@idEntrada, @DataVencto, 0, @Valor, @Parcela)
                """;
            var linhas = e.Vencimentos.Select(v => new
            {
                idEntrada,
                DataVencto = string.IsNullOrWhiteSpace(v.DataVencto)
                    ? 0L
                    : new DateTimeOffset(DateTime.SpecifyKind(DateTime.Parse(v.DataVencto), DateTimeKind.Local)).ToUnixTimeSeconds(),
                v.Valor,
                v.Parcela,
            }).ToList();
            await cnn.ExecuteAsync(new CommandDefinition(insV, linhas, tx, cancellationToken: ct));
        }
    }

    /// <summary>TotalProduto = soma dos itens; TotalPedido = TotalProduto + frete+seguro+despesas − desconto + IPI.</summary>
    private static async Task ConsolidarTotaisAsync(MySqlConnection cnn, System.Data.Common.DbTransaction tx,
        int idEntrada, EntradaGravacao e, CancellationToken ct)
    {
        await cnn.ExecuteAsync(new CommandDefinition("""
            UPDATE arq_entradas e SET
                e.TotalProduto = COALESCE((SELECT SUM(i.TotalProduto) FROM arq_entradasitens i WHERE i.idEntrada = e.idEntrada), 0),
                e.TotalPedido = COALESCE((SELECT SUM(i.TotalProduto) FROM arq_entradasitens i WHERE i.idEntrada = e.idEntrada), 0)
                    + @Frete + @Seguro + @Despesas - @Desconto + @IpiValor
            WHERE e.idEntrada = @idEntrada
            """, new { idEntrada, e.Frete, e.Seguro, e.Despesas, e.Desconto, e.IpiValor }, tx, cancellationToken: ct));
    }
}
