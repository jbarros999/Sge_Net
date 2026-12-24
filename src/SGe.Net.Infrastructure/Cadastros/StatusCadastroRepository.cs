using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Cadastros;
using SGe.Net.Domain.Common;

namespace SGe.Net.Infrastructure.Cadastros;

/// <summary>cad_status (multi-rotina, com formatação própria) via Dapper.</summary>
public sealed class StatusCadastroRepository(string connectionString) : IStatusCadastroRepository
{
    private const string Detalhe = """
        idStatus AS Id, idRotina AS IdRotina, COALESCE(Codigo,'') AS Codigo, COALESCE(Descricao,'') AS Descricao,
        COALESCE(Cor,'') AS Cor, (Bold = '1') AS Bold, (Italic = '1') AS Italic,
        (Strike = '1') AS Strike, (UnderLine = '1') AS Underline,
        COALESCE(FontName,'') AS FontName, Size, Weight, '' AS RotinaNome, 0 AS Riscado
        """;

    private static readonly Dictionary<string, string> Ordenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["id"] = "s.idStatus",
        ["codigo"] = "s.Codigo",
        ["descricao"] = "s.Descricao",
        ["rotina"] = "r.Descricao",
    };

    public async Task<PagedResult<StatusCadastro>> ListarAsync(CadastroFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        string coluna = Ordenacao.TryGetValue(filtro.OrdenarPor, out var c) ? c : "s.Descricao";
        string direcao = filtro.Descendente ? "DESC" : "ASC";
        bool temTermo = !string.IsNullOrWhiteSpace(filtro.Termo);
        string where = temTermo ? "WHERE s.Codigo LIKE @termo OR s.Descricao LIKE @termo" : "";

        var par = new DynamicParameters();
        if (temTermo) par.Add("termo", $"%{filtro.Termo!.Trim()}%");
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string sql = $"""
            SELECT COUNT(*) FROM cad_status s {where};
            SELECT s.idStatus AS Id, s.idRotina AS IdRotina, COALESCE(s.Codigo,'') AS Codigo, COALESCE(s.Descricao,'') AS Descricao,
                   COALESCE(s.Cor,'') AS Cor, (s.Bold = '1') AS Bold, (s.Italic = '1') AS Italic,
                   (s.Strike = '1') AS Strike, (s.UnderLine = '1') AS Underline,
                   COALESCE(s.FontName,'') AS FontName, s.Size, s.Weight,
                   COALESCE(r.Descricao,'') AS RotinaNome, CASE WHEN s.Strike = '1' THEN 1 ELSE 0 END AS Riscado
            FROM cad_status s
            LEFT JOIN _cad_rotinas r ON r.idRotina = s.idRotina
            {where} ORDER BY {coluna} {direcao}, s.idStatus {direcao} LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        // Lista usa a cor convertida p/ CSS (a edição usa o valor cru via ObterPorId).
        var itens = (await multi.ReadAsync<StatusCadastro>())
            .Select(x => x with { Cor = CorVb6.ParaCss(x.Cor) }).AsList();
        return new PagedResult<StatusCadastro>(itens, total, pagina, tamanho);
    }

    public async Task<StatusCadastro?> ObterPorIdAsync(int id, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.QuerySingleOrDefaultAsync<StatusCadastro>(new CommandDefinition(
            $"SELECT {Detalhe} FROM cad_status WHERE idStatus = @id", new { id }, cancellationToken: ct));
    }

    public async Task<int> CriarAsync(StatusCadastro item, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return (int)await cnn.ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO cad_status (idRotina, Descricao, Codigo, Cor, Bold, Italic, Strike, UnderLine, FontName, Size, Weight)
            VALUES (@IdRotina, @Descricao, @Codigo, @Cor,
                    IF(@Bold,'1','0'), IF(@Italic,'1','0'), IF(@Strike,'1','0'), IF(@Underline,'1','0'),
                    @FontName, @SizeFinal, @WeightFinal);
            SELECT LAST_INSERT_ID();
            """, Parametros(item), cancellationToken: ct));
    }

    public async Task<bool> AtualizarAsync(int id, StatusCadastro item, CancellationToken ct = default)
    {
        var par = new DynamicParameters(Parametros(item));
        par.Add("id", id);
        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            """
            UPDATE cad_status SET idRotina = @IdRotina, Descricao = @Descricao, Codigo = @Codigo, Cor = @Cor,
              Bold = IF(@Bold,'1','0'), Italic = IF(@Italic,'1','0'), Strike = IF(@Strike,'1','0'), UnderLine = IF(@Underline,'1','0'),
              FontName = @FontName, Size = @SizeFinal, Weight = @WeightFinal
            WHERE idStatus = @id
            """, par, cancellationToken: ct));
        return linhas > 0;
    }

    public async Task<bool> DescricaoExisteAsync(string descricao, int idRotina, int idExcluir, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS(SELECT 1 FROM cad_status WHERE Descricao = @descricao AND idRotina = @idRotina AND idStatus <> @idExcluir)",
            new { descricao = descricao.Trim(), idRotina, idExcluir }, cancellationToken: ct));
    }

    private static object Parametros(StatusCadastro i) => new
    {
        i.IdRotina,
        i.Descricao,
        i.Codigo,
        i.Cor,
        i.Bold,
        i.Italic,
        i.Strike,
        i.Underline,
        i.FontName,
        SizeFinal = i.Size > 0 ? i.Size : 8m,
        WeightFinal = i.Weight > 0 ? i.Weight : 400m,
    };
}
