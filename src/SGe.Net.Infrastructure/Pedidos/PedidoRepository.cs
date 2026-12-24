using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Pedidos;

namespace SGe.Net.Infrastructure.Pedidos;

/// <summary>
/// Acesso a arq_pedidos + arq_pedidositens (Dapper). Tipo (Saída/Entrada) = rotina do idStatus
/// (17/53). Grava um subconjunto core do header + os totais fiscais; itens por DELETE+reinsert.
/// </summary>
public sealed class PedidoRepository(string connectionString, IEmpresaAtual empresaAtual) : IPedidoRepository
{
    private static readonly Dictionary<string, string> ColunasOrdenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["data"] = "p.DataPedido",
        ["numero"] = "p.idPedido",
        ["total"] = "p.TotalPedido",
        ["status"] = "s.Descricao",
    };

    // Whitelist de filtro por coluna (FilterBar): chave -> expressão SQL. Anti-injection.
    private static readonly Dictionary<string, string> ColunasFiltro = new(StringComparer.OrdinalIgnoreCase)
    {
        ["numero"] = "p.idPedido",
        ["data"] = "DATE_FORMAT(FROM_UNIXTIME(p.DataPedido),'%d/%m/%Y')",
        ["correntista"] = "COALESCE(NULLIF(cor.RazaoSocial,''), cor.NomeFantasia, '')",
        ["status"] = "s.Descricao",
        ["total"] = "p.TotalPedido",
    };

    private const string ProjecaoHeader = """
        p.idPedido AS Id, p.idEmpresa AS IdEmpresa, CASE WHEN s.idRotina = 53 THEN 1 ELSE 0 END AS Tipo, p.idStatus AS IdStatus,
        COALESCE(s.Descricao,'') AS StatusDescricao, p.idCorrentista AS IdCorrentista,
        COALESCE(NULLIF(cor.RazaoSocial,''), cor.NomeFantasia, '') AS CorrentistaNome,
        p.idVendedor AS IdVendedor, p.idTransportador AS IdTransportador, p.idNatureza1 AS IdNatureza1,
        COALESCE(p.idNatureza2,0) AS IdNatureza2,
        p.idFormaPagto AS IdFormaPagto, p.idFormulaPagto AS IdFormulaPagto, COALESCE(p.PrazoPagto,'') AS PrazoPagto,
        CAST(p.Frete AS DECIMAL(12,3)) AS Frete, CAST(p.Seguro AS DECIMAL(12,3)) AS Seguro,
        CAST(p.Despesas AS DECIMAL(12,3)) AS Despesas, CAST(p.Desconto AS DECIMAL(12,3)) AS Desconto,
        COALESCE(p.Observacao,'') AS Observacao, COALESCE(p.DataPedido,0) AS DataPedido,
        COALESCE(cat.DESCRICAO,'') AS CategoriaCorrentista,
        CAST(p.TotalProduto AS DECIMAL(14,3)) AS TotalProduto, CAST(p.TotalPedido AS DECIMAL(14,3)) AS TotalPedido,
        CAST(p.ICMSBaseCalc AS DECIMAL(14,3)) AS IcmsBase, CAST(p.ICMSValor AS DECIMAL(14,3)) AS IcmsValor,
        CAST(p.ICMSIsento AS DECIMAL(14,3)) AS IcmsIsento, CAST(p.ICMSOutros AS DECIMAL(14,3)) AS IcmsOutros,
        CAST(p.ICMSBaseCalcSubst AS DECIMAL(14,3)) AS IcmsBaseSt, CAST(p.ICMSValorSubst AS DECIMAL(14,3)) AS IcmsValorSt,
        CAST(p.IPIBaseCalc AS DECIMAL(14,3)) AS IpiBase, CAST(p.IPIValor AS DECIMAL(14,3)) AS IpiValor,
        CAST(p.INSSValor AS DECIMAL(14,3)) AS InssValor,
        CAST(p.PISBASECALC AS DECIMAL(14,2)) AS PisBase, CAST(p.PIS AS DECIMAL(14,2)) AS PisValor,
        CAST(p.COFINSBASECALC AS DECIMAL(14,2)) AS CofinsBase, CAST(p.COFINS AS DECIMAL(14,2)) AS CofinsValor
        """;

    private const string ProjecaoItens = """
        SELECT idPedidoItem AS Id, idProduto AS IdProduto, idUnidade AS IdUnidade, idSitTrib AS IdSitTrib,
               idNatureza AS IdNatureza,
               (SELECT COALESCE(n.CFOP,'') FROM cad_naturezas n WHERE n.idNatureza = arq_pedidositens.idNatureza) AS Cfop,
               COALESCE(Codigo,'') AS Codigo, COALESCE(Descricao,'') AS Descricao,
               COALESCE(Unidade,'') AS Unidade, CAST(Quantidade AS DECIMAL(12,3)) AS Quantidade,
               CAST(PrecoUnitario AS DECIMAL(12,3)) AS PrecoUnitario, CAST(Desconto AS DECIMAL(12,3)) AS Desconto,
               CAST(TotalProduto AS DECIMAL(14,3)) AS TotalProduto,
               CAST(ICMSAliquota AS DECIMAL(7,2)) AS IcmsAliquota, CAST(ICMSIncidencia AS DECIMAL(7,2)) AS IcmsIncidencia,
               CAST(COALESCE(IVA,0) AS DECIMAL(9,3)) AS Iva, CAST(COALESCE(IPIAliquota,0) AS DECIMAL(9,3)) AS IpiAliquota,
               CAST(COALESCE(IPIIncidencia,0) AS DECIMAL(9,3)) AS IpiIncidencia,
               idSitTribPIS AS IdSitPis, CAST(PISIncidencia AS DECIMAL(12,2)) AS PisIncidencia, CAST(PISAliquota AS DECIMAL(12,2)) AS PisAliquota,
               idSitTribCOFINS AS IdSitCofins, CAST(COFINSIncidencia AS DECIMAL(12,2)) AS CofinsIncidencia, CAST(COFINSAliquota AS DECIMAL(12,2)) AS CofinsAliquota,
               idSitTribIPI AS IdSitIpi,
               CAST(ICMSBaseCalc AS DECIMAL(14,3)) AS IcmsBase, CAST(ICMSValor AS DECIMAL(14,3)) AS IcmsValor,
               CAST(ICMSBaseCalcSubst AS DECIMAL(14,3)) AS IcmsBaseSt, CAST(ICMSValorSubst AS DECIMAL(14,3)) AS IcmsValorSt,
               CAST(COALESCE(IPIBaseCalc,0) AS DECIMAL(14,3)) AS IpiBase, CAST(COALESCE(IPIValor,0) AS DECIMAL(14,3)) AS IpiValor,
               CAST(PISBasecalc AS DECIMAL(14,2)) AS PisBase, CAST(PISValor AS DECIMAL(14,2)) AS PisValor,
               CAST(COFINSBasecalc AS DECIMAL(14,2)) AS CofinsBase, CAST(COFINSValor AS DECIMAL(14,2)) AS CofinsValor
        FROM arq_pedidositens WHERE idPedido = @id ORDER BY idPedidoItem
        """;

    public async Task<PagedResult<PedidoListItem>> ListarAsync(PedidoFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        string coluna = ColunasOrdenacao.TryGetValue(filtro.OrdenarPor, out var c) ? c : "p.DataPedido";
        string direcao = filtro.Descendente ? "DESC" : "ASC";

        bool temTermo = !string.IsNullOrWhiteSpace(filtro.Termo);
        string filtroTermo = temTermo ? "AND (cor.RazaoSocial LIKE @termo OR cor.NomeFantasia LIKE @termo OR p.idPedido = @termoNum)" : "";

        var par = new DynamicParameters();
        par.Add("rotina", Pedido.Rotina(filtro.Tipo));
        par.Add("idEmpresa", empresaAtual.IdEmpresa);
        if (temTermo)
        {
            par.Add("termo", $"%{filtro.Termo!.Trim()}%");
            par.Add("termoNum", int.TryParse(filtro.Termo.Trim(), out var n) ? n : -1);
        }

        // Filtro por coluna (FilterBar): AND <expr whitelistado> LIKE %valor%, combinados com AND.
        string filtroColunas = "";
        if (filtro.Filtros is not null)
        {
            int idx = 0;
            foreach (var (chave, valor) in filtro.Filtros)
            {
                if (string.IsNullOrWhiteSpace(valor) || !ColunasFiltro.TryGetValue(chave, out var expr)) continue;
                string nome = $"fcol{idx++}";
                filtroColunas += $" AND {expr} LIKE @{nome}";
                par.Add(nome, $"%{valor.Trim()}%");
            }
        }

        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string sqlBase = $"""
            FROM arq_pedidos p
            JOIN cad_status s ON s.idStatus = p.idStatus AND s.idRotina = @rotina
            LEFT JOIN cad_correntistas cor ON cor.idCorrentista = p.idCorrentista
            WHERE p.idEmpresa = @idEmpresa {filtroTermo}{filtroColunas}
            """;

        string sql = $"""
            SELECT COUNT(*) {sqlBase};
            SELECT p.idPedido AS Id, COALESCE(p.DataPedido,0) AS DataPedido, p.idCorrentista AS IdCorrentista,
                   COALESCE(NULLIF(cor.RazaoSocial,''), cor.NomeFantasia, '') AS CorrentistaNome,
                   CAST(p.TotalPedido AS DECIMAL(14,3)) AS TotalPedido, COALESCE(s.Descricao,'') AS StatusDescricao,
                   (s.Codigo = '4') AS Cancelado
            {sqlBase}
            ORDER BY {coluna} {direcao}, p.idPedido {direcao}
            LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<PedidoListItem>()).AsList();
        return new PagedResult<PedidoListItem>(itens, total, pagina, tamanho);
    }

    public async Task<Pedido?> ObterAsync(int id, CancellationToken ct = default)
    {
        string sql = $"""
            SELECT {ProjecaoHeader}
            FROM arq_pedidos p
            LEFT JOIN cad_status s ON s.idStatus = p.idStatus
            LEFT JOIN cad_correntistas cor ON cor.idCorrentista = p.idCorrentista
            LEFT JOIN cad_categorias cat ON cat.idCategoria = cor.idCategoria
            WHERE p.idPedido = @id AND p.idEmpresa = @idEmpresa;
            {ProjecaoItens};
            SELECT Parcela, COALESCE(DataVencto,0) AS DataVencto, CAST(Valor AS DECIMAL(14,3)) AS Valor
            FROM arq_pedidosvenctos WHERE idPedido = @id ORDER BY Parcela;
            """;
        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(
            sql, new { id, idEmpresa = empresaAtual.IdEmpresa }, cancellationToken: ct));
        Pedido? header = await multi.ReadSingleOrDefaultAsync<Pedido>();
        if (header is null) return null;
        var itens = (await multi.ReadAsync<ItemPedido>()).AsList();
        var venctos = (await multi.ReadAsync<Vencimento>()).AsList();
        return header with { Itens = itens, Vencimentos = venctos };
    }

    public async Task<int> CriarAsync(Pedido p, CancellationToken ct = default)
    {
        long agora = DateTimeOffset.Now.ToUnixTimeSeconds();
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        const string insert = """
            INSERT INTO arq_pedidos
                (idGUID, idStatus, idEmpresa, idCorrentista, idVendedor, idTransportador, idNatureza1, idNatureza2,
                 idTransContabil, idFormaPagto, idFormulaPagto, PrazoPagto, Frete, Seguro, Despesas, Desconto, Observacao, DataPedido,
                 TotalProduto, TotalPedido, ICMSBaseCalc, ICMSValor, ICMSIsento, ICMSOutros, ICMSBaseCalcSubst,
                 ICMSValorSubst, IPIBaseCalc, IPIValor, INSSValor, PISBASECALC, PIS, COFINSBASECALC, COFINS)
            VALUES
                (UUID(), @IdStatus, @IdEmpresa, @IdCorrentista, @IdVendedor, @IdTransportador, @IdNatureza1, @IdNatureza2,
                 COALESCE(NULLIF((SELECT n.IDTRANSCONTABIL FROM cad_naturezas n WHERE n.idNatureza=@IdNatureza1),0), @TransContabilPadrao),
                 @IdFormaPagto, @IdFormulaPagto, @PrazoPagto, @Frete, @Seguro, @Despesas, @Desconto, @Observacao, @agora,
                 @TotalProduto, @TotalPedido, @IcmsBase, @IcmsValor, @IcmsIsento, @IcmsOutros, @IcmsBaseSt,
                 @IcmsValorSt, @IpiBase, @IpiValor, @InssValor, @PisBase, @PisValor, @CofinsBase, @CofinsValor);
            SELECT LAST_INSERT_ID();
            """;
        var par = ParametrosHeader(p);
        par.Add("IdEmpresa", empresaAtual.IdEmpresa);
        par.Add("IdStatus", Pedido.StatusAberto(p.Tipo));
        par.Add("TransContabilPadrao", Pedido.TransContabilPadrao(p.Tipo));
        par.Add("agora", agora);

        long id = await cnn.ExecuteScalarAsync<long>(new CommandDefinition(insert, par, tx, cancellationToken: ct));
        await ReinserirItensAsync(cnn, tx, (int)id, p.Itens, ct);
        await ReinserirVenctosAsync(cnn, tx, (int)id, p.Vencimentos, ct);
        await tx.CommitAsync(ct);
        return (int)id;
    }

    public async Task<bool> AtualizarAsync(int id, Pedido p, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        const string update = """
            UPDATE arq_pedidos SET
                idCorrentista=@IdCorrentista, idVendedor=@IdVendedor, idTransportador=@IdTransportador,
                idNatureza1=@IdNatureza1, idNatureza2=@IdNatureza2,
                idTransContabil=COALESCE(NULLIF((SELECT n.IDTRANSCONTABIL FROM cad_naturezas n WHERE n.idNatureza=@IdNatureza1),0), @TransContabilPadrao),
                idFormaPagto=@IdFormaPagto, idFormulaPagto=@IdFormulaPagto, PrazoPagto=@PrazoPagto,
                Frete=@Frete, Seguro=@Seguro, Despesas=@Despesas, Desconto=@Desconto, Observacao=@Observacao,
                DataAtualizacao=@agora, TotalProduto=@TotalProduto, TotalPedido=@TotalPedido, ICMSBaseCalc=@IcmsBase,
                ICMSValor=@IcmsValor, ICMSIsento=@IcmsIsento, ICMSOutros=@IcmsOutros, ICMSBaseCalcSubst=@IcmsBaseSt,
                ICMSValorSubst=@IcmsValorSt, IPIBaseCalc=@IpiBase, IPIValor=@IpiValor, INSSValor=@InssValor,
                PISBASECALC=@PisBase, PIS=@PisValor, COFINSBASECALC=@CofinsBase, COFINS=@CofinsValor
            WHERE idPedido=@id AND idEmpresa=@idEmpresa
            """;
        var par = ParametrosHeader(p);
        par.Add("id", id);
        par.Add("idEmpresa", empresaAtual.IdEmpresa);
        par.Add("TransContabilPadrao", Pedido.TransContabilPadrao(p.Tipo));
        par.Add("agora", DateTimeOffset.Now.ToUnixTimeSeconds());

        int linhas = await cnn.ExecuteAsync(new CommandDefinition(update, par, tx, cancellationToken: ct));
        if (linhas == 0) { await tx.RollbackAsync(ct); return false; }

        await cnn.ExecuteAsync(new CommandDefinition("DELETE FROM arq_pedidositens WHERE idPedido=@id", new { id }, tx, cancellationToken: ct));
        await ReinserirItensAsync(cnn, tx, id, p.Itens, ct);
        await cnn.ExecuteAsync(new CommandDefinition("DELETE FROM arq_pedidosvenctos WHERE idPedido=@id", new { id }, tx, cancellationToken: ct));
        await ReinserirVenctosAsync(cnn, tx, id, p.Vencimentos, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> CancelarAsync(int id, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        // Cancela com o status da rotina correta (descobre o tipo pelo status atual).
        const string sql = """
            UPDATE arq_pedidos p
            JOIN cad_status s ON s.idStatus = p.idStatus
            SET p.idStatus = IF(s.idRotina = 53, @entradaCancel, @saidaCancel), p.DataAtualizacao = @agora
            WHERE p.idPedido = @id AND p.idEmpresa = @idEmpresa
            """;
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(sql, new
        {
            id,
            entradaCancel = Pedido.StatusEntradaCancelado,
            saidaCancel = Pedido.StatusSaidaCancelado,
            agora = DateTimeOffset.Now.ToUnixTimeSeconds(),
            idEmpresa = empresaAtual.IdEmpresa,
        }, cancellationToken: ct));
        return linhas > 0;
    }

    public async Task<bool> DefinirStatusAsync(int id, int idStatus, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE arq_pedidos SET idStatus = @idStatus, DataAtualizacao = @agora WHERE idPedido = @id AND idEmpresa = @idEmpresa",
            new { id, idStatus, idEmpresa = empresaAtual.IdEmpresa, agora = DateTimeOffset.Now.ToUnixTimeSeconds() }, cancellationToken: ct));
        return linhas > 0;
    }

    public async Task<(bool CReceber, bool CPagar, bool Estoque)> FlagsNaturezaAsync(int idNatureza, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        var row = await cnn.QuerySingleOrDefaultAsync(new CommandDefinition(
            "SELECT (CReceber='S') AS r, (CPagar='S') AS p, (Estoque='S') AS e FROM cad_naturezas WHERE idNatureza = @idNatureza",
            new { idNatureza }, cancellationToken: ct));
        if (row is null) return (false, false, false);
        return (Convert.ToInt64(row.r) != 0, Convert.ToInt64(row.p) != 0, Convert.ToInt64(row.e) != 0);
    }

    public async Task<string> CfopNaturezaAsync(int idNatureza, CancellationToken ct = default)
    {
        if (idNatureza <= 0) return "";
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.ExecuteScalarAsync<string>(new CommandDefinition(
            "SELECT COALESCE(CFOP,'') FROM cad_naturezas WHERE idNatureza = @idNatureza",
            new { idNatureza }, cancellationToken: ct)) ?? "";
    }

    public async Task<string> CodigoFormulaPagtoAsync(int idFormulaPagto, CancellationToken ct = default)
    {
        if (idFormulaPagto <= 0) return "";
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.ExecuteScalarAsync<string>(new CommandDefinition(
            "SELECT COALESCE(Codigo,'') FROM tab_formulapagto WHERE idFormulaPagto = @idFormulaPagto",
            new { idFormulaPagto }, cancellationToken: ct)) ?? "";
    }

    public async Task<string> ObterCategoriaCorrentistaAsync(int idCorrentista, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        string? categoria = await cnn.ExecuteScalarAsync<string?>(new CommandDefinition("""
            SELECT COALESCE(cat.DESCRICAO,'')
            FROM cad_correntistas cor
            LEFT JOIN cad_categorias cat ON cat.idCategoria = cor.idCategoria
            WHERE cor.idCorrentista = @id
            """, new { id = idCorrentista }, cancellationToken: ct));
        return categoria ?? "";
    }

    private static DynamicParameters ParametrosHeader(Pedido p)
    {
        var par = new DynamicParameters();
        par.Add("IdCorrentista", p.IdCorrentista);
        par.Add("IdVendedor", p.IdVendedor);
        par.Add("IdTransportador", p.IdTransportador);
        par.Add("IdNatureza1", p.IdNatureza1);
        par.Add("IdNatureza2", p.IdNatureza2);
        par.Add("IdFormaPagto", p.IdFormaPagto);
        par.Add("IdFormulaPagto", p.IdFormulaPagto);
        par.Add("PrazoPagto", p.PrazoPagto ?? "");
        par.Add("Frete", p.Frete);
        par.Add("Seguro", p.Seguro);
        par.Add("Despesas", p.Despesas);
        par.Add("Desconto", p.Desconto);
        par.Add("Observacao", p.Observacao ?? "");
        par.Add("TotalProduto", p.TotalProduto);
        par.Add("TotalPedido", p.TotalPedido);
        par.Add("IcmsBase", p.IcmsBase);
        par.Add("IcmsValor", p.IcmsValor);
        par.Add("IcmsIsento", p.IcmsIsento);
        par.Add("IcmsOutros", p.IcmsOutros);
        par.Add("IcmsBaseSt", p.IcmsBaseSt);
        par.Add("IcmsValorSt", p.IcmsValorSt);
        par.Add("IpiBase", p.IpiBase);
        par.Add("IpiValor", p.IpiValor);
        par.Add("InssValor", p.InssValor);
        par.Add("PisBase", p.PisBase);
        par.Add("PisValor", p.PisValor);
        par.Add("CofinsBase", p.CofinsBase);
        par.Add("CofinsValor", p.CofinsValor);
        return par;
    }

    private static async Task ReinserirItensAsync(MySqlConnection cnn, System.Data.Common.DbTransaction tx,
        int idPedido, IReadOnlyList<ItemPedido> itens, CancellationToken ct)
    {
        if (itens.Count == 0) return;
        const string insert = """
            INSERT INTO arq_pedidositens
                (idPedido, idProduto, idUnidade, idSitTrib, idNatureza, Codigo, Descricao, Unidade,
                 Quantidade, PrecoUnitario, Desconto, TotalProduto, ICMSAliquota, ICMSIncidencia, IVA,
                 IPIAliquota, IPIIncidencia, idSitTribPIS, PISIncidencia, PISAliquota, idSitTribCOFINS,
                 COFINSIncidencia, COFINSAliquota, idSitTribIPI, ICMSBaseCalc, ICMSValor, ICMSBaseCalcSubst,
                 ICMSValorSubst, IPIBaseCalc, IPIValor, PISBasecalc, PISValor, COFINSBasecalc, COFINSValor)
            VALUES
                (@idPedido, @IdProduto, @IdUnidade, @IdSitTrib, @IdNatureza, @Codigo, @Descricao, @Unidade,
                 @Quantidade, @PrecoUnitario, @Desconto, @TotalProduto, @IcmsAliquota, @IcmsIncidencia, @Iva,
                 @IpiAliquota, @IpiIncidencia, @IdSitPis, @PisIncidencia, @PisAliquota, @IdSitCofins,
                 @CofinsIncidencia, @CofinsAliquota, @IdSitIpi, @IcmsBase, @IcmsValor, @IcmsBaseSt,
                 @IcmsValorSt, @IpiBase, @IpiValor, @PisBase, @PisValor, @CofinsBase, @CofinsValor)
            """;
        var linhas = itens.Select(i => new
        {
            idPedido,
            i.IdProduto,
            i.IdUnidade,
            i.IdSitTrib,
            i.IdNatureza,
            Codigo = i.Codigo ?? "",
            Descricao = i.Descricao ?? "",
            Unidade = i.Unidade ?? "",
            i.Quantidade,
            i.PrecoUnitario,
            i.Desconto,
            i.TotalProduto,
            i.IcmsAliquota,
            i.IcmsIncidencia,
            i.Iva,
            i.IpiAliquota,
            i.IpiIncidencia,
            i.IdSitPis,
            i.PisIncidencia,
            i.PisAliquota,
            i.IdSitCofins,
            i.CofinsIncidencia,
            i.CofinsAliquota,
            i.IdSitIpi,
            i.IcmsBase,
            i.IcmsValor,
            i.IcmsBaseSt,
            i.IcmsValorSt,
            i.IpiBase,
            i.IpiValor,
            i.PisBase,
            i.PisValor,
            i.CofinsBase,
            i.CofinsValor,
        }).ToList();
        await cnn.ExecuteAsync(new CommandDefinition(insert, linhas, tx, cancellationToken: ct));
    }

    private static async Task ReinserirVenctosAsync(MySqlConnection cnn, System.Data.Common.DbTransaction tx,
        int idPedido, IReadOnlyList<Vencimento> venctos, CancellationToken ct)
    {
        if (venctos.Count == 0) return;
        const string insert = """
            INSERT INTO arq_pedidosvenctos (idPedido, idNotaFiscal, idBanco, Parcela, DataVencto, Valor)
            VALUES (@idPedido, 0, 0, @Parcela, @DataVencto, @Valor)
            """;
        var linhas = venctos.Select(v => new { idPedido, v.Parcela, v.DataVencto, v.Valor }).ToList();
        await cnn.ExecuteAsync(new CommandDefinition(insert, linhas, tx, cancellationToken: ct));
    }
}
