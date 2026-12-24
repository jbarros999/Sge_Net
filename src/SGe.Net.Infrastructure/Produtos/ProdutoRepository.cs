using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Produtos;

namespace SGe.Net.Infrastructure.Produtos;

/// <summary>
/// Acesso a <c>cad_produtos</c> via Dapper. Colunas float/double do legado são convertidas
/// para DECIMAL no SQL (precisão monetária). Ordenação por whitelist (anti-injection).
/// </summary>
public sealed class ProdutoRepository(string connectionString) : IProdutoRepository
{
    // Projeção: aliases batem com as propriedades de Produto (Dapper mapeia direto).
    private const string Projecao = """
        idProduto                              AS Id,
        COALESCE(CODIGO,'')                    AS Codigo,
        COALESCE(DESCRESTOQUE,'')              AS DescricaoEstoque,
        COALESCE(DESCRNOTAFISCAL,'')           AS DescricaoNotaFiscal,
        COALESCE(CODIGOBARRAS,'')              AS CodigoBarras,
        COALESCE(NCM,'')                       AS Ncm,
        COALESCE(CFISCAL,'')                   AS CodigoFiscal,
        idSitTrib                              AS IdSituacaoTributaria,
        idUnidVolume                           AS IdUnidadeVolume,
        idUnidEmbal                            AS IdUnidadeEmbalagem,
        idCatProduto                           AS IdCategoria,
        idFornecedor                           AS IdFornecedor,
        idStatus                               AS IdStatus,
        CAST(PrecoCusto  AS DECIMAL(12,3))     AS PrecoCusto,
        CAST(CustoMedio  AS DECIMAL(12,3))     AS CustoMedio,
        CAST(PrecoVenda  AS DECIMAL(12,3))     AS PrecoVenda,
        CAST(PrecoMinimo AS DECIMAL(12,3))     AS PrecoMinimo,
        CAST(PrecoMaximo AS DECIMAL(12,3))     AS PrecoMaximo,
        CAST(Margem      AS DECIMAL(12,3))     AS Margem,
        CAST(QuantEstoque AS DECIMAL(12,3))    AS QuantidadeEstoque,
        CAST(EstMinimo   AS DECIMAL(12,3))     AS EstoqueMinimo,
        CAST(EstMaximo   AS DECIMAL(12,3))     AS EstoqueMaximo,
        CAST(ICMSAliquota   AS DECIMAL(7,2))   AS IcmsAliquota,
        CAST(ICMSIncidencia AS DECIMAL(7,2))   AS IcmsIncidencia,
        CAST(IPIAliquota    AS DECIMAL(7,2))   AS IpiAliquota,
        CAST(IPIIncidencia  AS DECIMAL(7,2))   AS IpiIncidencia,
        CAST(MargemValorAgregado AS DECIMAL(12,2)) AS MargemValorAgregado,
        CAST(AliqICMSST     AS DECIMAL(12,3))  AS AliquotaIcmsSt,
        CAST(PercReducaoST  AS DECIMAL(12,3))  AS PercentualReducaoSt,
        EhMateriaPrima                         AS EhMateriaPrima,
        EhProdutoAcabado                       AS EhProdutoAcabado
        
        """;

    // Whitelist de ordenação: chave da API -> coluna real.
    private static readonly Dictionary<string, string> ColunasOrdenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["codigo"] = "CODIGO",
        ["descricao"] = "DESCRESTOQUE",
        ["precoVenda"] = "PrecoVenda",
        ["estoque"] = "QuantEstoque",
        ["status"] = "s.Descricao",
    };

    public async Task<PagedResult<Produto>> ListarAsync(ProdutoFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;

        string coluna = ColunasOrdenacao.TryGetValue(filtro.OrdenarPor, out var c) ? c : "DESCRESTOQUE";
        string direcao = filtro.Descendente ? "DESC" : "ASC";

        bool temTermo = !string.IsNullOrWhiteSpace(filtro.Termo);
        string where = temTermo ? "WHERE CODIGO LIKE @termo OR DESCRESTOQUE LIKE @termo" : "";

        var parametros = new DynamicParameters();
        if (temTermo) parametros.Add("termo", $"%{filtro.Termo!.Trim()}%");
        parametros.Add("limite", tamanho);
        parametros.Add("offset", (pagina - 1) * tamanho);

        string sql = $"""
            SELECT COUNT(*) FROM cad_produtos {where};
            SELECT {Projecao}, COALESCE(s.Descricao,'') AS StatusDescricao
            FROM cad_produtos
            LEFT JOIN (SELECT idStatus AS ChaveStatus, Descricao FROM cad_status) s
                ON s.ChaveStatus = cad_produtos.idStatus
            {where}
            ORDER BY {coluna} {direcao}, idProduto {direcao}
            LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, parametros, cancellationToken: ct));

        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<Produto>()).AsList();

        return new PagedResult<Produto>(itens, total, pagina, tamanho);
    }

    public async Task<Produto?> ObterPorIdAsync(int id, CancellationToken ct = default)
    {
        string sql = $"SELECT {Projecao} FROM cad_produtos WHERE idProduto = @id";
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.QuerySingleOrDefaultAsync<Produto>(
            new CommandDefinition(sql, new { id }, cancellationToken: ct));
    }

    public async Task<ProdutoFiscal?> ObterFiscalAsync(int id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT p.idProduto AS Id, COALESCE(p.CODIGO,'') AS Codigo, COALESCE(p.DESCRESTOQUE,'') AS Descricao,
                   p.idUnidVolume AS IdUnidade, COALESCE(u.Sigla,'') AS Unidade,
                   p.EhProdutoAcabado AS EhProdutoAcabado, p.EhMateriaPrima AS EhMateriaPrima,
                   CAST(p.PrecoVenda AS DECIMAL(12,3)) AS PrecoVenda, p.idSitTrib AS IdSitTrib,
                   CAST(p.ICMSAliquota AS DECIMAL(7,2)) AS IcmsAliquota, CAST(p.ICMSIncidencia AS DECIMAL(7,2)) AS IcmsIncidencia,
                   CAST(p.MargemValorAgregado AS DECIMAL(12,2)) AS Iva,
                   p.idSitIPI AS IdSitIpi, CAST(p.IPIAliquota AS DECIMAL(7,2)) AS IpiAliquota, CAST(p.IPIIncidencia AS DECIMAL(7,2)) AS IpiIncidencia,
                   p.idSitPIS AS IdSitPis, CAST(p.IncidenciaPIS AS DECIMAL(12,2)) AS PisIncidencia, CAST(p.AliquotaPIS AS DECIMAL(12,2)) AS PisAliquota,
                   p.idSitCOFINS AS IdSitCofins, CAST(p.IncidenciaCOFINS AS DECIMAL(12,2)) AS CofinsIncidencia, CAST(p.AliquotaCOFINS AS DECIMAL(12,2)) AS CofinsAliquota
            FROM cad_produtos p
            LEFT JOIN cad_unidades u ON u.idUnidade = p.idUnidVolume
            WHERE p.idProduto = @id
            """;
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.QuerySingleOrDefaultAsync<ProdutoFiscal>(new CommandDefinition(sql, new { id }, cancellationToken: ct));
    }

    // ---------------------------------------------------------------- ESCRITA

    public async Task<int> CriarAsync(ProdutoGravacao produto, CancellationToken ct = default)
    {
        long agora = DateTimeOffset.Now.ToUnixTimeSeconds();

        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        var par = new DynamicParameters(produto);
        par.Add("dataCadastro", agora);

        // 1) cad_produtos (idProduto auto_increment; idGUID=UUID(); DataCadastro=agora)
        long id = await cnn.ExecuteScalarAsync<long>(new CommandDefinition(
            SqlInsertProduto, par, tx, cancellationToken: ct));

        // 2) código = id quando não informado (mesma regra do funSave)
        if (string.IsNullOrWhiteSpace(produto.Codigo))
        {
            await cnn.ExecuteAsync(new CommandDefinition(
                "UPDATE cad_produtos SET Codigo = @cod WHERE idProduto = @id",
                new { cod = id.ToString(), id }, tx, cancellationToken: ct));
        }

        // 3) estoque inicial — movimento de abertura zerado (idNatureza=524)
        await cnn.ExecuteAsync(new CommandDefinition(
            SqlInsertEstoqueInicial, new { id, data = agora }, tx, cancellationToken: ct));

        // 4) inclui o produto em todas as tabelas de preço
        await cnn.ExecuteAsync(new CommandDefinition(
            SqlInserirEmTabelasPreco, new { id }, tx, cancellationToken: ct));

        await tx.CommitAsync(ct);
        return (int)id;
    }

    public async Task<bool> AtualizarAsync(int id, ProdutoGravacao produto, CancellationToken ct = default)
    {
        // Código só é regravado quando informado (não apaga o existente em edição).
        string setCodigo = string.IsNullOrWhiteSpace(produto.Codigo) ? "" : ", Codigo = @Codigo";

        var par = new DynamicParameters(produto);
        par.Add("id", id);
        par.Add("dataAtualizacao", DateTimeOffset.Now.ToUnixTimeSeconds());

        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            string.Format(SqlUpdateProduto, setCodigo), par, cancellationToken: ct));
        return linhas > 0;
    }

    public async Task<bool> InativarAsync(int id, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE cad_produtos SET idStatus = @inativo WHERE idProduto = @id",
            new { inativo = ProdutoGravacao.StatusInativo, id }, cancellationToken: ct));
        return linhas > 0;
    }

    private const string SqlInsertProduto = """
        INSERT INTO cad_produtos
        ( idStatus, idCatProduto, idNCM, idCatNCM, idSitTrib, idUnidEmbal, idUnidVolume, idGUID,
          idSitPIS, idSitCOFINS, idSitIPI, Codigo, DescrEstoque, DescrNotaFiscal, CodigoBarras, CFiscal, Observacao,
          idFornecedor, PrecoCusto, CustoMedio, Margem, MargemMinima, MargemMaxima, PrecoVenda, PrecoMinimo, PrecoMaximo,
          EstMinimo, EstMaximo, EstMedio, ICMSAliquota, ICMSIncidencia, IPIAliquota, IPIIncidencia,
          QuantEmbal, PesoBruto, PesoLiquido, QuantVolume, Largura, Altura, Comprimento, DataCadastro, NCM,
          idModBCST, MargemValorAgregado, AliqICMSST, PercReducaoST, ValorAgregado,
          IncidenciaPIS, AliquotaPIS, IncidenciaCOFINS, AliquotaCOFINS, EhProdutoAcabado, EhMateriaPrima )
        VALUES
        ( @IdStatus, @IdCategoria, 0, 0, @IdSituacaoTributaria, @IdUnidadeEmbalagem, @IdUnidadeVolume, UUID(),
          @IdSituacaoPis, @IdSituacaoCofins, @IdSituacaoIpi, @Codigo, @DescricaoEstoque, @DescricaoNotaFiscal, @CodigoBarras, @CodigoFiscal, @Observacao,
          @IdFornecedor, @PrecoCusto, @CustoMedio, @Margem, @MargemMinima, @MargemMaxima, @PrecoVenda, @PrecoMinimo, @PrecoMaximo,
          @EstoqueMinimo, @EstoqueMaximo, @EstoqueMedio, @IcmsAliquota, @IcmsIncidencia, @IpiAliquota, @IpiIncidencia,
          @QuantidadeEmbalagem, @PesoBruto, @PesoLiquido, @QuantidadeVolume, @Largura, @Altura, @Comprimento, @dataCadastro, @Ncm,
          @IdModalidadeBcSt, @MargemValorAgregado, @AliquotaIcmsSt, @PercentualReducaoSt, @ValorAgregado,
          @IncidenciaPis, @AliquotaPis, @IncidenciaCofins, @AliquotaCofins, @EhProdutoAcabado, @EhMateriaPrima );
        SELECT LAST_INSERT_ID();
        """;

    // {0} = ", Codigo = @Codigo" quando informado.
    private const string SqlUpdateProduto = """
        UPDATE cad_produtos SET
          idStatus = @IdStatus, idCatProduto = @IdCategoria, idSitTrib = @IdSituacaoTributaria,
          idUnidEmbal = @IdUnidadeEmbalagem, idUnidVolume = @IdUnidadeVolume,
          idSitPIS = @IdSituacaoPis, idSitCOFINS = @IdSituacaoCofins, idSitIPI = @IdSituacaoIpi,
          DescrEstoque = @DescricaoEstoque, DescrNotaFiscal = @DescricaoNotaFiscal, CodigoBarras = @CodigoBarras,
          CFiscal = @CodigoFiscal, Observacao = @Observacao, idFornecedor = @IdFornecedor,
          PrecoCusto = @PrecoCusto, CustoMedio = @CustoMedio, Margem = @Margem, MargemMinima = @MargemMinima, MargemMaxima = @MargemMaxima,
          PrecoVenda = @PrecoVenda, PrecoMinimo = @PrecoMinimo, PrecoMaximo = @PrecoMaximo,
          EstMinimo = @EstoqueMinimo, EstMaximo = @EstoqueMaximo, EstMedio = @EstoqueMedio,
          ICMSAliquota = @IcmsAliquota, ICMSIncidencia = @IcmsIncidencia, IPIAliquota = @IpiAliquota, IPIIncidencia = @IpiIncidencia,
          QuantEmbal = @QuantidadeEmbalagem, PesoBruto = @PesoBruto, PesoLiquido = @PesoLiquido, QuantVolume = @QuantidadeVolume,
          Largura = @Largura, Altura = @Altura, Comprimento = @Comprimento, NCM = @Ncm,
          idModBCST = @IdModalidadeBcSt, MargemValorAgregado = @MargemValorAgregado, AliqICMSST = @AliquotaIcmsSt,
          PercReducaoST = @PercentualReducaoSt, ValorAgregado = @ValorAgregado,
          IncidenciaPIS = @IncidenciaPis, AliquotaPIS = @AliquotaPis, IncidenciaCOFINS = @IncidenciaCofins, AliquotaCOFINS = @AliquotaCofins,
          DataAtualizacao = @dataAtualizacao{0},
          EhProdutoAcabado = @EhProdutoAcabado, EhMateriaPrima = @EhMateriaPrima
        WHERE idProduto = @id
        """;

    private const string SqlInsertEstoqueInicial = """
        INSERT INTO arq_estoque
        ( idGUID, idProduto, idCatProduto, idFornecedor, idEmbalagem, idUnidade, idNatureza, Codigo, Data, Documento, Justificativa,
          PrecoCusto, CustoMedio, Margem, PrecoVenda, MargemMinima, PrecoMinimo, PrecoMaximo, MargemMaxima,
          SaldoAnterior, Saida, Entrada, Reserva, EntradaConsig, SaidaConsig, SaldoConsig, EntradaBonif, SaidaBonif, SaldoBonif,
          Transferencia, Quebra, SaldoAtual )
        SELECT UUID(), p.idProduto, p.idCatProduto, p.idFornecedor, p.idUnidEmbal, p.idUnidVolume, 524, p.Codigo, @data, '', 'GERADO NO CADASTRO DO PRODUTO',
          0, 0, 0, 0, 0, 0, 0, 0,
          0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
          0, 0, 0
        FROM cad_produtos p WHERE p.idProduto = @id
        """;

    private const string SqlInserirEmTabelasPreco = """
        INSERT INTO tab_tabprecositens (idTabPreco, idProduto, PrecoVenda, PrecoMinimo, PrecoMaximo)
        SELECT idTabPreco, @id, 0, 0, 0 FROM tab_tabprecos
        """;
}
