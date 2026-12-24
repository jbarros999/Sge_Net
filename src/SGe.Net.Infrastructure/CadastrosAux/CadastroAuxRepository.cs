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
        if (meta.TemDataCriacao) { nomes.Add("DataCriacao"); vals.Add("UNIX_TIMESTAMP()"); }

        var par = new DynamicParameters();
        foreach (var c in cols) par.Add(c.Prop, NormalizarValor(meta, c.Prop, valores[c.Prop]));

        string sql = $"INSERT INTO {meta.Tabela} ({string.Join(", ", nomes)}) VALUES ({string.Join(", ", vals)}); SELECT LAST_INSERT_ID();";
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.ExecuteScalarAsync<long>(new CommandDefinition(sql, par, cancellationToken: ct));
    }

    public async Task<bool> AtualizarAsync(CadastroAuxMeta meta, long id, IReadOnlyDictionary<string, object?> valores, CancellationToken ct = default)
    {
        var cols = meta.Colunas.Where(c => c.Editavel && valores.ContainsKey(c.Prop)).ToList();
        if (cols.Count == 0) return false;

        var par = new DynamicParameters();
        foreach (var c in cols) par.Add(c.Prop, NormalizarValor(meta, c.Prop, valores[c.Prop]));
        par.Add("__id", id);

        string sets = string.Join(", ", cols.Select(c => $"{c.Coluna} = @{c.Prop}"));
        string sql = $"UPDATE {meta.Tabela} SET {sets} WHERE {meta.Pk} = @__id";
        await using var cnn = new MySqlConnection(connectionString);
        int n = await cnn.ExecuteAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        return n > 0;
    }

    public async Task<IReadOnlyList<string>> ValidarAsync(
        CadastroAuxMeta meta, long? id, IReadOnlyDictionary<string, object?> valores, CancellationToken ct = default)
    {
        if (!string.Equals(meta.Slug, "plano-contas", StringComparison.OrdinalIgnoreCase))
            return [];

        var erros = new List<string>();
        Dictionary<string, object?>? atual = id.HasValue ? await ObterAsync(meta, id.Value, ct) : null;
        if (id.HasValue && atual is null) return [];

        object? Ler(string prop) => valores.TryGetValue(prop, out var v) ? v : atual?.GetValueOrDefault(prop);

        string codigo = (Ler("codigo")?.ToString() ?? "").Trim();
        string descricao = (Ler("descricao")?.ToString() ?? "").Trim();
        int idNatureza = ConverterInt(Ler("idNatureza"));
        int idCategoria = ConverterInt(Ler("idCategoria"));
        int idStatus = ConverterInt(Ler("idStatus"));
        decimal saldoInicial = ConverterDecimal(Ler("saldoInicial"));

        if (codigo.Length == 0) erros.Add("Informe o código da conta.");
        else if (codigo.Length > 8) erros.Add("O código da conta deve ter no máximo 8 caracteres.");

        if (descricao.Length == 0) erros.Add("Informe a descrição da conta.");
        else if (descricao.Length > 60) erros.Add("A descrição da conta deve ter no máximo 60 caracteres.");

        if (idNatureza is not (1 or 2)) erros.Add("Selecione a natureza da conta (Sintética ou Analítica).");
        if (idStatus is not (1 or 2)) erros.Add("Selecione o status da conta (Ativo ou Inativo).");
        if (idNatureza == 1 && saldoInicial != 0)
            erros.Add("Contas sintéticas não devem possuir saldo inicial. Lance o saldo apenas em contas analíticas.");

        await using var cnn = new MySqlConnection(connectionString);

        if (codigo.Length is > 0 and <= 8)
        {
            int dup = await cnn.ExecuteScalarAsync<int>(new CommandDefinition(
                "SELECT COUNT(*) FROM cad_contas WHERE Codigo = @codigo AND (@id IS NULL OR idConta <> @id)",
                new { codigo, id }, cancellationToken: ct));
            if (dup > 0) erros.Add($"Já existe uma conta cadastrada com o código '{codigo}'.");
        }

        if (idCategoria > 0)
        {
            int catOk = await cnn.ExecuteScalarAsync<int>(new CommandDefinition(
                "SELECT COUNT(*) FROM cad_contasreferencial WHERE idReferencial = @idCategoria",
                new { idCategoria }, cancellationToken: ct));
            if (catOk == 0) erros.Add("Grupo referencial inválido.");
        }

        if (id.HasValue && idNatureza == 2 && codigo.Length > 0)
        {
            string codigoAtual = (atual?.GetValueOrDefault("codigo")?.ToString() ?? codigo).Trim();
            int filhas = await cnn.ExecuteScalarAsync<int>(new CommandDefinition("""
                SELECT COUNT(*) FROM cad_contas
                WHERE idConta <> @id
                  AND Codigo LIKE CONCAT(@prefixo, '%')
                  AND LENGTH(Codigo) > LENGTH(@prefixo)
                """, new { id = id.Value, prefixo = codigoAtual }, cancellationToken: ct));
            if (filhas > 0)
                erros.Add("Esta conta possui subcontas e não pode ser alterada para Analítica.");
        }

        return erros;
    }

    private static object? NormalizarValor(CadastroAuxMeta meta, string prop, object? valor)
    {
        if (string.Equals(meta.Slug, "plano-contas", StringComparison.OrdinalIgnoreCase))
        {
            if (prop == "codigo" || prop == "descricao") return (valor?.ToString() ?? "").Trim();
            if (prop == "saldoInicial" && valor is null) return 0m;
        }
        return valor;
    }

    private static int ConverterInt(object? v) => v switch
    {
        null => 0,
        int i => i,
        long l => (int)l,
        byte b => b,
        sbyte sb => sb,
        short s => s,
        ushort us => us,
        decimal d => (int)d,
        string s when int.TryParse(s.Trim(), out var n) => n,
        _ => Convert.ToInt32(v),
    };

    private static decimal ConverterDecimal(object? v) => v switch
    {
        null => 0m,
        decimal d => d,
        int i => i,
        long l => l,
        double db => Convert.ToDecimal(db),
        string s when decimal.TryParse(s.Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var n) => n,
        _ => Convert.ToDecimal(v),
    };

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
