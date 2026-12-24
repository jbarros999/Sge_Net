using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Cadastros;
using SGe.Net.Domain.Common;

namespace SGe.Net.Infrastructure.Cadastros;

/// <summary>tab_sittrib (Situação Tributária ICMS — pilar fiscal) via Dapper. Flags enum('N','S') ↔ bool.</summary>
public sealed class SituacaoTributariaRepository(string connectionString) : ISituacaoTributariaRepository
{
    private const string Campos = """
        idSitTrib AS Id, idStatus AS IdStatus, idCategoria AS IdCategoria,
        COALESCE(Codigo,'') AS Codigo, COALESCE(Descricao,'') AS Descricao,
        (Isento = 'S') AS Isento, (ICMS = 'S') AS Icms, (ICMSSubst = 'S') AS IcmsSubst,
        (IPI = 'S') AS Ipi, (VALORICMS = 'S') AS ValorIcms
        """;

    // Mesma projeção com prefixo t. (lista usa JOIN com cad_status).
    private const string CamposLista = """
        t.idSitTrib AS Id, t.idStatus AS IdStatus, t.idCategoria AS IdCategoria,
        COALESCE(t.Codigo,'') AS Codigo, COALESCE(t.Descricao,'') AS Descricao,
        COALESCE(s.Descricao,'') AS StatusDescricao,
        (t.Isento = 'S') AS Isento, (t.ICMS = 'S') AS Icms, (t.ICMSSubst = 'S') AS IcmsSubst,
        (t.IPI = 'S') AS Ipi, (t.VALORICMS = 'S') AS ValorIcms
        """;

    private static readonly Dictionary<string, string> Ordenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["id"] = "t.idSitTrib",
        ["codigo"] = "t.Codigo",
        ["descricao"] = "t.Descricao",
        ["status"] = "s.Descricao",
    };

    public async Task<PagedResult<SituacaoTributaria>> ListarAsync(CadastroFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        string coluna = Ordenacao.TryGetValue(filtro.OrdenarPor, out var c) ? c : "t.Codigo";
        string direcao = filtro.Descendente ? "DESC" : "ASC";
        bool temTermo = !string.IsNullOrWhiteSpace(filtro.Termo);
        string where = temTermo ? "WHERE t.Codigo LIKE @termo OR t.Descricao LIKE @termo" : "";

        var par = new DynamicParameters();
        if (temTermo) par.Add("termo", $"%{filtro.Termo!.Trim()}%");
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string sql = $"""
            SELECT COUNT(*) FROM tab_sittrib t {where};
            SELECT {CamposLista}, CASE WHEN s.Strike = '1' THEN 1 ELSE 0 END AS Riscado, COALESCE(s.Cor,'') AS Cor
            FROM tab_sittrib t LEFT JOIN cad_status s ON s.idStatus = t.idStatus
            {where} ORDER BY {coluna} {direcao}, t.idSitTrib {direcao} LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<SituacaoTributaria>())
            .Select(t => t with { Cor = CorVb6.ParaCss(t.Cor) }).AsList();
        return new PagedResult<SituacaoTributaria>(itens, total, pagina, tamanho);
    }

    public async Task<SituacaoTributaria?> ObterPorIdAsync(int id, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.QuerySingleOrDefaultAsync<SituacaoTributaria>(new CommandDefinition(
            $"SELECT {Campos}, 0 AS Riscado, '' AS Cor FROM tab_sittrib WHERE idSitTrib = @id", new { id }, cancellationToken: ct));
    }

    public async Task<int> CriarAsync(SituacaoTributaria item, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return (int)await cnn.ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO tab_sittrib (idStatus, idCategoria, Codigo, Descricao, Isento, ICMS, ICMSSubst, IPI, VALORICMS)
            VALUES (@IdStatusFinal, @IdCategoria, @Codigo, @Descricao,
                    IF(@Isento,'S','N'), IF(@Icms,'S','N'), IF(@IcmsSubst,'S','N'), IF(@Ipi,'S','N'), IF(@ValorIcms,'S','N'));
            SELECT LAST_INSERT_ID();
            """, Parametros(item), cancellationToken: ct));
    }

    public async Task<bool> AtualizarAsync(int id, SituacaoTributaria item, CancellationToken ct = default)
    {
        var par = new DynamicParameters(Parametros(item));
        par.Add("id", id);
        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            """
            UPDATE tab_sittrib SET idStatus = @IdStatusFinal, idCategoria = @IdCategoria, Codigo = @Codigo, Descricao = @Descricao,
              Isento = IF(@Isento,'S','N'), ICMS = IF(@Icms,'S','N'), ICMSSubst = IF(@IcmsSubst,'S','N'),
              IPI = IF(@Ipi,'S','N'), VALORICMS = IF(@ValorIcms,'S','N')
            WHERE idSitTrib = @id
            """, par, cancellationToken: ct));
        return linhas > 0;
    }

    public async Task<bool> CodigoExisteAsync(string codigo, int idExcluir, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS(SELECT 1 FROM tab_sittrib WHERE Codigo = @codigo AND idSitTrib <> @idExcluir)",
            new { codigo = codigo.Trim(), idExcluir }, cancellationToken: ct));
    }

    private static object Parametros(SituacaoTributaria i) => new
    {
        i.IdCategoria,
        i.Codigo,
        i.Descricao,
        i.Isento,
        i.Icms,
        i.IcmsSubst,
        i.Ipi,
        i.ValorIcms,
        IdStatusFinal = i.IdStatus > 0 ? i.IdStatus : 1,
    };
}
