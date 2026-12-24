using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Cadastros;
using SGe.Net.Domain.Common;

namespace SGe.Net.Infrastructure.Cadastros;

/// <summary>tab_modbcst (Modalidade de determinação da BC do ICMS-ST) via Dapper.</summary>
public sealed class ModalidadeBcStRepository(string connectionString) : IModalidadeBcStRepository
{
    private const string Projecao = "IdModBcST AS Id, COALESCE(DescrModBcSt,'') AS Descricao";

    private static readonly Dictionary<string, string> Ordenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["id"] = "IdModBcST",
        ["descricao"] = "DescrModBcSt",
    };

    public async Task<PagedResult<ModalidadeBcSt>> ListarAsync(CadastroFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        string coluna = Ordenacao.TryGetValue(filtro.OrdenarPor, out var c) ? c : "DescrModBcSt";
        string direcao = filtro.Descendente ? "DESC" : "ASC";
        bool temTermo = !string.IsNullOrWhiteSpace(filtro.Termo);
        string where = temTermo ? "WHERE DescrModBcSt LIKE @termo" : "";

        var par = new DynamicParameters();
        if (temTermo) par.Add("termo", $"%{filtro.Termo!.Trim()}%");
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string sql = $"""
            SELECT COUNT(*) FROM tab_modbcst {where};
            SELECT {Projecao} FROM tab_modbcst {where} ORDER BY {coluna} {direcao}, IdModBcST {direcao} LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<ModalidadeBcSt>()).AsList();
        return new PagedResult<ModalidadeBcSt>(itens, total, pagina, tamanho);
    }

    public async Task<ModalidadeBcSt?> ObterPorIdAsync(int id, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.QuerySingleOrDefaultAsync<ModalidadeBcSt>(new CommandDefinition(
            $"SELECT {Projecao} FROM tab_modbcst WHERE IdModBcST = @id", new { id }, cancellationToken: ct));
    }

    public async Task<int> CriarAsync(ModalidadeBcSt item, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return (int)await cnn.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO tab_modbcst (DescrModBcSt) VALUES (@Descricao); SELECT LAST_INSERT_ID();",
            item, cancellationToken: ct));
    }

    public async Task<bool> AtualizarAsync(int id, ModalidadeBcSt item, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE tab_modbcst SET DescrModBcSt = @Descricao WHERE IdModBcST = @id",
            new { item.Descricao, id }, cancellationToken: ct));
        return linhas > 0;
    }

    public async Task<bool> DescricaoExisteAsync(string descricao, int idExcluir, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS(SELECT 1 FROM tab_modbcst WHERE DescrModBcSt = @descricao AND IdModBcST <> @idExcluir)",
            new { descricao = descricao.Trim(), idExcluir }, cancellationToken: ct));
    }
}
