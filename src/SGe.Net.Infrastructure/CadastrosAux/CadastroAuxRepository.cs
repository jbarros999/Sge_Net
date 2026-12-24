using Dapper;
using MySqlConnector;
using SGe.Net.Application.CadastrosAux;
using SGe.Net.Domain.Common;

namespace SGe.Net.Infrastructure.CadastrosAux;

/// <summary>
/// CRUD genérico de cadastros auxiliares dirigido por metadados (CadastroAuxMeta). Tabela e colunas
/// vêm SEMPRE da whitelist do registry (nunca do request) → sem injeção; valores são parametrizados.
/// </summary>
public sealed class CadastroAuxRepository(string connectionString) : ICadastroAuxRepository
{
    public async Task<PagedResult<Dictionary<string, object?>>> ListarAsync(
        CadastroAuxMeta meta, CadastroAuxFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        bool temStatus = meta.Colunas.Any(c => string.Equals(c.Coluna, "idStatus", StringComparison.OrdinalIgnoreCase));
        string statusJoin = temStatus ? "LEFT JOIN cad_status s ON s.idStatus = t.idStatus" : "";
        string ordem = temStatus && string.Equals(filtro.OrdenarPor, "status", StringComparison.OrdinalIgnoreCase)
            ? "s.Descricao"
            : $"t.{ResolverOrdem(meta, filtro.OrdenarPor)}";
        string direcao = filtro.Descendente ? "DESC" : "ASC";

        bool temTermo = !string.IsNullOrWhiteSpace(filtro.Termo) && meta.BuscaColunas.Count > 0;
        string where = temTermo
            ? "WHERE (" + string.Join(" OR ", meta.BuscaColunas.Select(c => $"t.{c} LIKE @termo")) + ")"
            : "";

        string projecao = $"t.{meta.Pk} AS id, " +
            string.Join(", ", meta.Colunas.Select(c => $"t.{c.Coluna} AS {c.Prop}")) +
            (temStatus ? ", COALESCE(s.Descricao,'') AS statusDescricao" : "");

        var par = new DynamicParameters();
        if (temTermo) par.Add("termo", $"%{filtro.Termo!.Trim()}%");
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string sql = $"""
            SELECT COUNT(*) FROM {meta.Tabela} t {statusJoin} {where};
            SELECT {projecao} FROM {meta.Tabela} t {statusJoin} {where}
            ORDER BY {ordem} {direcao}, t.{meta.Pk} {direcao}
            LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var linhas = (await multi.ReadAsync()).Select(ParaDicionario).ToList();
        return new PagedResult<Dictionary<string, object?>>(linhas, total, pagina, tamanho);
    }

    public async Task<Dictionary<string, object?>?> ObterAsync(CadastroAuxMeta meta, long id, CancellationToken ct = default)
    {
        string projecao = $"{meta.Pk} AS id, " + string.Join(", ", meta.Colunas.Select(c => $"{c.Coluna} AS {c.Prop}"));
        string sql = $"SELECT {projecao} FROM {meta.Tabela} WHERE {meta.Pk} = @id LIMIT 1";
        await using var cnn = new MySqlConnection(connectionString);
        var linha = await cnn.QuerySingleOrDefaultAsync(new CommandDefinition(sql, new { id }, cancellationToken: ct));
        return linha is null ? null : ParaDicionario(linha);
    }

    public async Task<long> CriarAsync(CadastroAuxMeta meta, IReadOnlyDictionary<string, object?> valores, CancellationToken ct = default)
    {
        var cols = meta.Colunas.Where(c => c.Editavel && valores.ContainsKey(c.Prop)).ToList();
        var nomes = cols.Select(c => c.Coluna).ToList();
        var vals = cols.Select(c => $"@{c.Prop}").ToList();
        if (meta.TemGuid) { nomes.Add("idGUID"); vals.Add("UUID()"); }

        var par = new DynamicParameters();
        foreach (var c in cols) par.Add(c.Prop, valores[c.Prop]);

        string sql = $"INSERT INTO {meta.Tabela} ({string.Join(", ", nomes)}) VALUES ({string.Join(", ", vals)}); SELECT LAST_INSERT_ID();";
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.ExecuteScalarAsync<long>(new CommandDefinition(sql, par, cancellationToken: ct));
    }

    public async Task<bool> AtualizarAsync(CadastroAuxMeta meta, long id, IReadOnlyDictionary<string, object?> valores, CancellationToken ct = default)
    {
        var cols = meta.Colunas.Where(c => c.Editavel && valores.ContainsKey(c.Prop)).ToList();
        if (cols.Count == 0) return false;

        var par = new DynamicParameters();
        foreach (var c in cols) par.Add(c.Prop, valores[c.Prop]);
        par.Add("__id", id);

        string sets = string.Join(", ", cols.Select(c => $"{c.Coluna} = @{c.Prop}"));
        string sql = $"UPDATE {meta.Tabela} SET {sets} WHERE {meta.Pk} = @__id";
        await using var cnn = new MySqlConnection(connectionString);
        int n = await cnn.ExecuteAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        return n > 0;
    }

    /// <summary>Ordenação só por coluna whitelistada (prop → coluna); senão a coluna padrão do metadado.</summary>
    private static string ResolverOrdem(CadastroAuxMeta meta, string? ordenarPor)
    {
        if (string.Equals(ordenarPor, "id", StringComparison.OrdinalIgnoreCase)) return meta.Pk;
        var col = meta.Colunas.FirstOrDefault(c => string.Equals(c.Prop, ordenarPor, StringComparison.OrdinalIgnoreCase));
        return col?.Coluna ?? meta.OrdemColuna;
    }

    private static Dictionary<string, object?> ParaDicionario(dynamic linha) =>
        ((IDictionary<string, object>)linha).ToDictionary(kv => kv.Key, kv => (object?)kv.Value);
}
