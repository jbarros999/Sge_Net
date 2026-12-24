using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Cadastros;
using SGe.Net.Domain.Common;

namespace SGe.Net.Infrastructure.Cadastros;

/// <summary>cad_categorias (multi-rotina) via Dapper. Versão plana (sem hierarquia idPai/idRoot).</summary>
public sealed class CategoriaRepository(string connectionString) : ICategoriaRepository
{
    private const string Detalhe = """
        idCategoria AS Id, idRotina AS IdRotina, idStatus AS IdStatus,
        COALESCE(CODIGO,'') AS Codigo, COALESCE(DESCRICAO,'') AS Descricao, COALESCE(OBSERVACAO,'') AS Observacao,
        '' AS RotinaNome, 0 AS Riscado, '' AS Cor
        """;

    private static readonly Dictionary<string, string> Ordenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["id"] = "c.idCategoria",
        ["codigo"] = "c.CODIGO",
        ["descricao"] = "c.DESCRICAO",
        ["rotina"] = "r.Descricao",
        ["status"] = "s.Descricao",
    };

    public async Task<PagedResult<Categoria>> ListarAsync(CadastroFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        string coluna = Ordenacao.TryGetValue(filtro.OrdenarPor, out var c) ? c : "c.DESCRICAO";
        string direcao = filtro.Descendente ? "DESC" : "ASC";
        bool temTermo = !string.IsNullOrWhiteSpace(filtro.Termo);
        string where = temTermo ? "WHERE c.CODIGO LIKE @termo OR c.DESCRICAO LIKE @termo" : "";

        var par = new DynamicParameters();
        if (temTermo) par.Add("termo", $"%{filtro.Termo!.Trim()}%");
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string sql = $"""
            SELECT COUNT(*) FROM cad_categorias c {where};
            SELECT c.idCategoria AS Id, c.idRotina AS IdRotina, c.idStatus AS IdStatus,
                   COALESCE(c.CODIGO,'') AS Codigo, COALESCE(c.DESCRICAO,'') AS Descricao, COALESCE(c.OBSERVACAO,'') AS Observacao,
                   COALESCE(r.Descricao,'') AS RotinaNome,
                   COALESCE(s.Descricao,'') AS StatusDescricao,
                   CASE WHEN s.Strike = '1' THEN 1 ELSE 0 END AS Riscado, COALESCE(s.Cor,'') AS Cor
            FROM cad_categorias c
            LEFT JOIN _cad_rotinas r ON r.idRotina = c.idRotina
            LEFT JOIN cad_status s ON s.idStatus = c.idStatus
            {where} ORDER BY {coluna} {direcao}, c.idCategoria {direcao} LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<Categoria>())
            .Select(x => x with { Cor = CorVb6.ParaCss(x.Cor) }).AsList();
        return new PagedResult<Categoria>(itens, total, pagina, tamanho);
    }

    public async Task<Categoria?> ObterPorIdAsync(int id, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.QuerySingleOrDefaultAsync<Categoria>(new CommandDefinition(
            $"SELECT {Detalhe} FROM cad_categorias WHERE idCategoria = @id", new { id }, cancellationToken: ct));
    }

    public async Task<int> CriarAsync(Categoria item, CancellationToken ct = default)
    {
        var par = new { item.IdRotina, item.Codigo, item.Descricao, item.Observacao, IdStatus = item.IdStatus > 0 ? item.IdStatus : 1 };
        await using var cnn = new MySqlConnection(connectionString);
        return (int)await cnn.ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO cad_categorias (idPai, idRoot, idRotina, idStatus, CODIGO, DESCRICAO, OBSERVACAO, Image, SelectedImage)
            VALUES (0, 0, @IdRotina, @IdStatus, @Codigo, @Descricao, @Observacao, 0, 0);
            SELECT LAST_INSERT_ID();
            """, par, cancellationToken: ct));
    }

    public async Task<bool> AtualizarAsync(int id, Categoria item, CancellationToken ct = default)
    {
        var par = new { item.IdRotina, item.Codigo, item.Descricao, item.Observacao, IdStatus = item.IdStatus > 0 ? item.IdStatus : 1, id };
        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            """
            UPDATE cad_categorias SET idRotina = @IdRotina, idStatus = @IdStatus,
              CODIGO = @Codigo, DESCRICAO = @Descricao, OBSERVACAO = @Observacao
            WHERE idCategoria = @id
            """, par, cancellationToken: ct));
        return linhas > 0;
    }

    public async Task<bool> DescricaoExisteAsync(string descricao, int idRotina, int idExcluir, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS(SELECT 1 FROM cad_categorias WHERE DESCRICAO = @descricao AND idRotina = @idRotina AND idCategoria <> @idExcluir)",
            new { descricao = descricao.Trim(), idRotina, idExcluir }, cancellationToken: ct));
    }
}
