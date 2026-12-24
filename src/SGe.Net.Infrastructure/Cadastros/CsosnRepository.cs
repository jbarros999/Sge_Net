using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Cadastros;
using SGe.Net.Domain.Common;

namespace SGe.Net.Infrastructure.Cadastros;

/// <summary>tab_csosn (CSOSN do Simples Nacional) via Dapper. Flags enum('S','N') ↔ bool.</summary>
public sealed class CsosnRepository(string connectionString) : ICsosnRepository
{
    private const string Projecao = """
        IdCSOSN AS Id, idStatus AS IdStatus, CSOSN AS Codigo, COALESCE(Descricao,'') AS Descricao,
        (Entrada = 'E') AS Entrada, (Ativo = 'S') AS Ativo, (ICMS = 'S') AS Icms,
        (Isento = 'S') AS Isento, (ICMSSubst = 'S') AS IcmsSubst, (IPI = 'S') AS Ipi,
        CASE WHEN Ativo = 'S' THEN 'Ativo' ELSE 'Inativo' END AS StatusDescricao
        """;

    private static readonly Dictionary<string, string> Ordenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["id"] = "IdCSOSN",
        ["codigo"] = "CSOSN",
        ["descricao"] = "Descricao",
        ["status"] = "CASE WHEN Ativo = 'S' THEN 0 ELSE 1 END",
    };

    public async Task<PagedResult<Csosn>> ListarAsync(CadastroFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        string coluna = Ordenacao.TryGetValue(filtro.OrdenarPor, out var c) ? c : "Descricao";
        string direcao = filtro.Descendente ? "DESC" : "ASC";
        bool temTermo = !string.IsNullOrWhiteSpace(filtro.Termo);
        string where = temTermo ? "WHERE Descricao LIKE @termo OR CAST(CSOSN AS CHAR) LIKE @termo" : "";

        var par = new DynamicParameters();
        if (temTermo) par.Add("termo", $"%{filtro.Termo!.Trim()}%");
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string sql = $"""
            SELECT COUNT(*) FROM tab_csosn {where};
            SELECT {Projecao}, (Ativo = 'N') AS Riscado, '' AS Cor
            FROM tab_csosn {where} ORDER BY {coluna} {direcao}, IdCSOSN {direcao} LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<Csosn>()).AsList();
        return new PagedResult<Csosn>(itens, total, pagina, tamanho);
    }

    public async Task<Csosn?> ObterPorIdAsync(int id, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.QuerySingleOrDefaultAsync<Csosn>(new CommandDefinition(
            $"SELECT {Projecao}, 0 AS Riscado, '' AS Cor FROM tab_csosn WHERE IdCSOSN = @id", new { id }, cancellationToken: ct));
    }

    public async Task<int> CriarAsync(Csosn item, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return (int)await cnn.ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO tab_csosn (idStatus, CSOSN, Descricao, Entrada, Ativo, ICMS, Isento, ICMSSubst, IPI)
            VALUES (@IdStatusFinal, @Codigo, @Descricao,
                    IF(@Entrada,'E','S'), IF(@Ativo,'S','N'), IF(@Icms,'S','N'),
                    IF(@Isento,'S','N'), IF(@IcmsSubst,'S','N'), IF(@Ipi,'S','N'));
            SELECT LAST_INSERT_ID();
            """, Parametros(item), cancellationToken: ct));
    }

    public async Task<bool> AtualizarAsync(int id, Csosn item, CancellationToken ct = default)
    {
        var par = new DynamicParameters(Parametros(item));
        par.Add("id", id);
        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            """
            UPDATE tab_csosn SET idStatus = @IdStatusFinal, CSOSN = @Codigo, Descricao = @Descricao,
              Entrada = IF(@Entrada,'E','S'), Ativo = IF(@Ativo,'S','N'), ICMS = IF(@Icms,'S','N'),
              Isento = IF(@Isento,'S','N'), ICMSSubst = IF(@IcmsSubst,'S','N'), IPI = IF(@Ipi,'S','N')
            WHERE IdCSOSN = @id
            """, par, cancellationToken: ct));
        return linhas > 0;
    }

    public async Task<bool> CodigoExisteAsync(int codigo, int idExcluir, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS(SELECT 1 FROM tab_csosn WHERE CSOSN = @codigo AND IdCSOSN <> @idExcluir)",
            new { codigo, idExcluir }, cancellationToken: ct));
    }

    public async Task<bool> InativarAsync(int id, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE tab_csosn SET Ativo = 'N' WHERE IdCSOSN = @id", new { id }, cancellationToken: ct));
        return linhas > 0;
    }

    private static object Parametros(Csosn i) => new
    {
        i.Codigo,
        i.Descricao,
        i.Entrada,
        i.Ativo,
        i.Icms,
        i.Isento,
        i.IcmsSubst,
        i.Ipi,
        IdStatusFinal = i.IdStatus > 0 ? i.IdStatus : 1,
    };
}
