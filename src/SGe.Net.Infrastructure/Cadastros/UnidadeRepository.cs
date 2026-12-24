using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Cadastros;
using SGe.Net.Domain.Common;

namespace SGe.Net.Infrastructure.Cadastros;

/// <summary>cad_unidades (unidades de medida) via Dapper.</summary>
public sealed class UnidadeRepository(string connectionString) : IUnidadeRepository
{
    // Detalhe (sem formatação de status).
    private const string Projecao = """
        idUnidade AS Id, idStatus AS IdStatus,
        COALESCE(Codigo,'') AS Codigo, COALESCE(Descricao,'') AS Descricao, COALESCE(Sigla,'') AS Sigla
        """;

    // Listagem: traz a formatação dirigida pelo status (inativo = riscado), padrão do SGe.
    private const string ProjecaoLista = """
        u.idUnidade AS Id, u.idStatus AS IdStatus,
        COALESCE(u.Codigo,'') AS Codigo, COALESCE(u.Descricao,'') AS Descricao, COALESCE(u.Sigla,'') AS Sigla,
        COALESCE(s.Descricao,'') AS StatusDescricao,
        CASE WHEN s.Strike = '1' THEN 1 ELSE 0 END AS Riscado, COALESCE(s.Cor,'') AS Cor
        """;

    private static readonly Dictionary<string, string> Ordenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["id"] = "u.idUnidade",
        ["codigo"] = "u.Codigo",
        ["descricao"] = "u.Descricao",
        ["sigla"] = "u.Sigla",
        ["status"] = "s.Descricao",
    };

    public async Task<PagedResult<Unidade>> ListarAsync(CadastroFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        string coluna = Ordenacao.TryGetValue(filtro.OrdenarPor, out var c) ? c : "u.Descricao";
        string direcao = filtro.Descendente ? "DESC" : "ASC";
        bool temTermo = !string.IsNullOrWhiteSpace(filtro.Termo);
        string where = temTermo ? "WHERE Codigo LIKE @termo OR Descricao LIKE @termo OR Sigla LIKE @termo" : "";

        var par = new DynamicParameters();
        if (temTermo) par.Add("termo", $"%{filtro.Termo!.Trim()}%");
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string whereU = temTermo ? "WHERE u.Codigo LIKE @termo OR u.Descricao LIKE @termo OR u.Sigla LIKE @termo" : "";
        string sql = $"""
            SELECT COUNT(*) FROM cad_unidades {where};
            SELECT {ProjecaoLista} FROM cad_unidades u
            LEFT JOIN cad_status s ON s.idStatus = u.idStatus
            {whereU} ORDER BY {coluna} {direcao}, u.idUnidade {direcao} LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<Unidade>())
            .Select(u => u with { Cor = CorVb6.ParaCss(u.Cor) })
            .AsList();
        return new PagedResult<Unidade>(itens, total, pagina, tamanho);
    }

    public async Task<Unidade?> ObterPorIdAsync(int id, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.QuerySingleOrDefaultAsync<Unidade>(new CommandDefinition(
            $"SELECT {Projecao} FROM cad_unidades WHERE idUnidade = @id", new { id }, cancellationToken: ct));
    }

    public async Task<int> CriarAsync(Unidade item, CancellationToken ct = default)
    {
        // idStatus NOT NULL; default Ativo (1) quando não informado.
        var par = new { item.Codigo, item.Descricao, item.Sigla, IdStatus = item.IdStatus > 0 ? item.IdStatus : 1 };
        await using var cnn = new MySqlConnection(connectionString);
        return (int)await cnn.ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO cad_unidades (idStatus, Codigo, Descricao, Sigla)
            VALUES (@IdStatus, @Codigo, @Descricao, @Sigla);
            SELECT LAST_INSERT_ID();
            """, par, cancellationToken: ct));
    }

    public async Task<bool> AtualizarAsync(int id, Unidade item, CancellationToken ct = default)
    {
        var par = new { item.Codigo, item.Descricao, item.Sigla, IdStatus = item.IdStatus > 0 ? item.IdStatus : 1, id };
        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE cad_unidades SET idStatus = @IdStatus, Codigo = @Codigo, Descricao = @Descricao, Sigla = @Sigla WHERE idUnidade = @id",
            par, cancellationToken: ct));
        return linhas > 0;
    }

    public async Task<bool> SiglaExisteAsync(string sigla, int idExcluir, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS(SELECT 1 FROM cad_unidades WHERE Sigla = @sigla AND idUnidade <> @idExcluir)",
            new { sigla = sigla.Trim(), idExcluir }, cancellationToken: ct));
    }
}
