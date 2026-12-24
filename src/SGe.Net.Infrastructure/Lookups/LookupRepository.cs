using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Lookups;

namespace SGe.Net.Infrastructure.Lookups;

/// <summary>
/// Lookups da ficha de Produto (Dapper). Status e Categorias são multi-rotina no SGe;
/// a rotina de Produtos na base sge_select é a <see cref="RotinaProdutos"/> (descoberta no
/// schema: cad_status.idRotina e cad_categorias.idRoot dos 220 produtos).
/// </summary>
public sealed class LookupRepository(string connectionString) : ILookupRepository
{
    private const int RotinaProdutos = 12;
    private const int RotinaUsuario = 48;
    private const int RotinaCorrentista = 98;

    public async Task<IReadOnlyList<ItemLookup>> StatusProdutoAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idStatus AS Id, COALESCE(Descricao,'') AS Descricao
            FROM cad_status WHERE idRotina = @rotina ORDER BY Descricao
            """;
        return await ConsultarAsync(sql, new { rotina = RotinaProdutos }, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> CategoriasProdutoAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idCategoria AS Id, COALESCE(DESCRICAO,'') AS Descricao
            FROM cad_categorias WHERE idRoot = @rotina ORDER BY DESCRICAO
            """;
        return await ConsultarAsync(sql, new { rotina = RotinaProdutos }, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> UnidadesAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idUnidade AS Id,
                   CONCAT(COALESCE(Sigla,''), ' - ', COALESCE(Descricao,'')) AS Descricao
            FROM cad_unidades ORDER BY Sigla
            """;
        return await ConsultarAsync(sql, null, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> SituacoesTributariasAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idSitTrib AS Id,
                   CONCAT(COALESCE(Codigo,''), ' ', COALESCE(Descricao,'')) AS Descricao
            FROM tab_sittrib ORDER BY Codigo
            """;
        return await ConsultarAsync(sql, null, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> RotinasAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idRotina AS Id, COALESCE(Descricao,'') AS Descricao
            FROM _cad_rotinas ORDER BY Descricao
            """;
        return await ConsultarAsync(sql, null, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> StatusUsuarioAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idStatus AS Id, COALESCE(Descricao,'') AS Descricao
            FROM cad_status WHERE idRotina = @rotina ORDER BY Codigo
            """;
        return await ConsultarAsync(sql, new { rotina = RotinaUsuario }, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> CategoriasUsuarioAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idCategoria AS Id, COALESCE(DESCRICAO,'') AS Descricao
            FROM cad_categorias WHERE idRoot = @rotina ORDER BY DESCRICAO
            """;
        return await ConsultarAsync(sql, new { rotina = RotinaUsuario }, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> BuscarCorrentistasAsync(string? termo, int limite = 200, CancellationToken ct = default)
    {
        int top = limite is < 1 or > 500 ? 200 : limite;
        bool temTermo = !string.IsNullOrWhiteSpace(termo);
        string where = temTermo
            ? "WHERE RAZAOSOCIAL LIKE @termo OR NOMEFANTASIA LIKE @termo OR LOCAL LIKE @termo"
            : "";

        string sql = $"""
            SELECT idCorrentista AS Id,
                   TRIM(CONCAT(
                       COALESCE(NULLIF(TRIM(RAZAOSOCIAL),''), NULLIF(TRIM(NOMEFANTASIA),''), ''),
                       CASE
                           WHEN NULLIF(TRIM(LOCAL),'') IS NULL THEN ''
                           WHEN COALESCE(NULLIF(TRIM(RAZAOSOCIAL),''), NULLIF(TRIM(NOMEFANTASIA),''), '') = ''
                               THEN TRIM(LOCAL)
                           ELSE CONCAT(' - ', TRIM(LOCAL))
                       END
                   )) AS Descricao
            FROM cad_correntistas
            {where}
            ORDER BY RAZAOSOCIAL, LOCAL
            LIMIT @top
            """;

        var par = new DynamicParameters();
        par.Add("top", top);
        if (temTermo) par.Add("termo", $"%{termo!.Trim()}%");
        return await ConsultarAsync(sql, par, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> BuscarFornecedoresAsync(string? termo, int limite = 200, CancellationToken ct = default)
    {
        int top = limite is < 1 or > 500 ? 200 : limite;
        bool temTermo = !string.IsNullOrWhiteSpace(termo);
        string where = temTermo ? "WHERE c.RAZAOSOCIAL LIKE @termo OR c.NOMEFANTASIA LIKE @termo" : "";

        string sql = $"""
            SELECT f.idFornecedor AS Id, COALESCE(c.RAZAOSOCIAL,'') AS Descricao
            FROM cad_fornecedores f
            JOIN cad_correntistas c ON c.idCorrentista = f.idCorrentista
            {where}
            ORDER BY c.RAZAOSOCIAL
            LIMIT @top
            """;

        var par = new DynamicParameters();
        par.Add("top", top);
        if (temTermo) par.Add("termo", $"%{termo!.Trim()}%");
        return await ConsultarAsync(sql, par, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> BuscarProdutosAsync(string? termo, int limite = 50, CancellationToken ct = default)
    {
        int top = limite is < 1 or > 2000 ? 1000 : limite;
        bool temTermo = !string.IsNullOrWhiteSpace(termo);
        string where = temTermo ? "WHERE p.CODIGO LIKE @termo OR p.DescrEstoque LIKE @termo" : "";

        string sql = $"""
            SELECT p.idProduto AS Id,
                   TRIM(CONCAT(COALESCE(p.CODIGO,''), ' - ', COALESCE(p.DescrEstoque,''))) AS Descricao
            FROM cad_produtos p
            {where}
            ORDER BY p.DescrEstoque
            LIMIT @top
            """;

        var par = new DynamicParameters();
        par.Add("top", top);
        if (temTermo) par.Add("termo", $"%{termo!.Trim()}%");
        return await ConsultarAsync(sql, par, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> BancosAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idBanco AS Id, TRIM(CONCAT(COALESCE(Codigo,''),' - ',COALESCE(Descricao,''))) AS Descricao
            FROM tab_bancos ORDER BY Descricao
            """;
        return await ConsultarAsync(sql, null, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> TransacoesContabeisAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idTransContabil AS Id, TRIM(CONCAT(COALESCE(Codigo,''),' - ',COALESCE(Descricao,''))) AS Descricao
            FROM cad_transcontabil WHERE idStatus <> 62 ORDER BY Descricao
            """;
        return await ConsultarAsync(sql, null, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> ContasContabeisAsync(bool somenteAnaliticas = false, CancellationToken ct = default)
    {
        string where = somenteAnaliticas ? "WHERE idNatureza = 2" : "";
        string sql = $"""
            SELECT idConta AS Id, TRIM(CONCAT(COALESCE(Codigo,''),' - ',COALESCE(Descricao,''))) AS Descricao
            FROM cad_contas {where} ORDER BY Codigo
            """;
        return await ConsultarAsync(sql, null, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> ContasReferenciaisAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idReferencial AS Id, TRIM(CONCAT(COALESCE(Codigo,''),' - ',COALESCE(Descricao,''))) AS Descricao
            FROM cad_contasreferencial ORDER BY Codigo
            """;
        return await ConsultarAsync(sql, null, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> StatusPorRotinaAsync(int idRotina, CancellationToken ct = default)
    {
        const string sql = """
            SELECT idStatus AS Id, COALESCE(Descricao,'') AS Descricao FROM cad_status WHERE idRotina = @rotina ORDER BY idStatus
            """;
        return await ConsultarAsync(sql, new { rotina = idRotina }, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> NaturezasJuridicasAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idNatJuridica AS Id,
                   TRIM(CONCAT(COALESCE(Codigo,''), ' ', COALESCE(Descricao,''))) AS Descricao
            FROM tab_natjuridica ORDER BY Descricao
            """;
        return await ConsultarAsync(sql, null, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> UfsAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idUF AS Id, CONCAT(COALESCE(Sigla,''), ' - ', COALESCE(Descricao,'')) AS Descricao
            FROM cad_uf ORDER BY Sigla
            """;
        return await ConsultarAsync(sql, null, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> MunicipiosAsync(int idUf, CancellationToken ct = default)
    {
        const string sql = """
            SELECT idMunicipio AS Id, COALESCE(DESCRICAO,'') AS Descricao
            FROM tab_municipio WHERE idUF = @idUf ORDER BY DESCRICAO
            """;
        return await ConsultarAsync(sql, new { idUf }, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> PaisesAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idPais AS Id, COALESCE(Descricao,'') AS Descricao
            FROM tab_pais ORDER BY Descricao
            """;
        return await ConsultarAsync(sql, null, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> MeiosContatoAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idMeiosContato AS Id, COALESCE(DESCRICAO,'') AS Descricao
            FROM cad_meioscontato ORDER BY DESCRICAO
            """;
        return await ConsultarAsync(sql, null, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> StatusCorrentistaAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idStatus AS Id, COALESCE(Descricao,'') AS Descricao
            FROM cad_status WHERE idRotina = @rotina ORDER BY Codigo
            """;
        return await ConsultarAsync(sql, new { rotina = RotinaCorrentista }, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> CategoriasCorrentistaAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idCategoria AS Id, COALESCE(DESCRICAO,'') AS Descricao
            FROM cad_categorias WHERE idRoot = @rotina ORDER BY DESCRICAO
            """;
        return await ConsultarAsync(sql, new { rotina = RotinaCorrentista }, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> FormasPagamentoAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idFormaPagto AS Id, TRIM(CONCAT(COALESCE(Sigla,''), ' ', COALESCE(Descricao,''))) AS Descricao
            FROM tab_formapagto ORDER BY Descricao
            """;
        return await ConsultarAsync(sql, null, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> FormulasPagamentoAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idFormulaPagto AS Id, COALESCE(Descricao,'') AS Descricao
            FROM tab_formulapagto ORDER BY Descricao
            """;
        return await ConsultarAsync(sql, null, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> TabelasPrecoAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idTabPreco AS Id, COALESCE(Descricao,'') AS Descricao
            FROM tab_tabprecos ORDER BY Descricao
            """;
        return await ConsultarAsync(sql, null, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> VendedoresAsync(CancellationToken ct = default) =>
        await PapelCorrentistaAsync("cad_vendedores", "idVendedor", ct);

    public async Task<IReadOnlyList<ItemLookup>> CompradoresAsync(CancellationToken ct = default) =>
        await PapelCorrentistaAsync("cad_compradores", "idComprador", ct);

    public async Task<IReadOnlyList<ItemLookup>> TransportadoresAsync(CancellationToken ct = default) =>
        await PapelCorrentistaAsync("cad_transportadores", "idTransportador", ct);

    public async Task<IReadOnlyList<ItemLookup>> ComissoesAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idComissao AS Id, TRIM(CONCAT(COALESCE(Codigo,''), ' ', COALESCE(Descricao,''))) AS Descricao
            FROM cad_comissoes ORDER BY Descricao
            """;
        return await ConsultarAsync(sql, null, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> FuncionariosAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idFuncionario AS Id, COALESCE(NULLIF(RazaoSocial,''), NomeFantasia, Codigo, '') AS Descricao
            FROM cad_funcionarios ORDER BY Descricao
            """;
        return await ConsultarAsync(sql, null, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> CategoriasPorRotinaAsync(int idRotina, CancellationToken ct = default)
    {
        const string sql = """
            SELECT idCategoria AS Id, COALESCE(DESCRICAO,'') AS Descricao
            FROM cad_categorias WHERE idRoot = @idRotina ORDER BY DESCRICAO
            """;
        return await ConsultarAsync(sql, new { idRotina }, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> NaturezasAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idNatureza AS Id, TRIM(CONCAT(COALESCE(CFOP,''), ' ', COALESCE(NATUREZA,''))) AS Descricao
            FROM cad_naturezas WHERE Ativo = 'S' ORDER BY CFOP
            """;
        return await ConsultarAsync(sql, null, ct);
    }

    /// <summary>Papel-correntista como lookup: id = PK do papel, descrição = razão social do correntista.</summary>
    private async Task<IReadOnlyList<ItemLookup>> PapelCorrentistaAsync(string tabela, string pk, CancellationToken ct)
    {
        string sql = $"""
            SELECT p.{pk} AS Id, COALESCE(NULLIF(c.RazaoSocial,''), c.NomeFantasia, '') AS Descricao
            FROM {tabela} p
            JOIN cad_correntistas c ON c.idCorrentista = p.idCorrentista
            ORDER BY Descricao
            """;
        return await ConsultarAsync(sql, null, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> CategoriasEnderecoAsync(CancellationToken ct = default)
    {
        // Filhos da categoria ENDEREÇOS (idPai 30): 519 Faturamento / 520 Entrega / 521 Cobrança.
        const string sql = "SELECT idCategoria AS Id, COALESCE(DESCRICAO,'') AS Descricao FROM cad_categorias WHERE idPai = 30 ORDER BY idCategoria";
        return await ConsultarAsync(sql, null, ct);
    }

    public async Task<IReadOnlyList<ItemLookup>> BuscarCnaeAsync(string? termo, int limite = 50, CancellationToken ct = default)
    {
        int top = limite is < 1 or > 500 ? 50 : limite;
        bool temTermo = !string.IsNullOrWhiteSpace(termo);
        string where = temTermo ? "WHERE Codigo LIKE @termo OR Descricao LIKE @termo" : "";
        string sql = $"""
            SELECT idCNAE AS Id, TRIM(CONCAT(COALESCE(Codigo,''), ' - ', COALESCE(Descricao,''))) AS Descricao
            FROM tab_cnae {where} ORDER BY Codigo LIMIT {top}
            """;
        return await ConsultarAsync(sql, temTermo ? new { termo = $"%{termo!.Trim()}%" } : null, ct);
    }

    private async Task<IReadOnlyList<ItemLookup>> ConsultarAsync(string sql, object? par, CancellationToken ct)
    {
        await using var cnn = new MySqlConnection(connectionString);
        var itens = await cnn.QueryAsync<ItemLookup>(new CommandDefinition(sql, par, cancellationToken: ct));
        return itens.AsList();
    }
}
