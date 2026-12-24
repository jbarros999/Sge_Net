using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Cadastros;
using SGe.Net.Domain.Common;

namespace SGe.Net.Infrastructure.Cadastros;

/// <summary>cad_naturezas (subconjunto) via Dapper. ICMS/ISubst = tinyint(1) (bool direto);
/// Ativo/Estoque/Entrada/Saida/PIS/COFINS = enum('N','S').</summary>
public sealed class NaturezaRepository(string connectionString) : INaturezaRepository
{
    private const string Campos = """
        idNatureza AS Id, idUF AS IdUf, COALESCE(CFOP,'') AS Cfop, COALESCE(NATUREZA,'') AS Nome,
        COALESCE(Observacao,'') AS Observacao,
        CASE WHEN Ativo = 'S' THEN 'Ativo' ELSE 'Inativo' END AS StatusDescricao,
        CSOSN AS Csosn, ICMS AS Icms, ISubst AS ISubst,
        (Ativo = 'S') AS Ativo, (Estoque = 'S') AS Estoque, (Entrada = 'S') AS Entrada,
        (Saida = 'S') AS Saida, (PIS = 'S') AS Pis, (COFINS = 'S') AS Cofins,
        IDTRANSCONTABIL AS IdTransContabil, IDNATUREZA2 AS IdNatureza2,
        (CONTROLAREMESSA = 'S') AS ControlaRemessa, (GERALOTE = 'S') AS GeraLote,
        (Custo = 'S') AS Custo, (Result = 'S') AS Result, (CReceber = 'S') AS CReceber, (CPagar = 'S') AS CPagar
        """;

    private static readonly Dictionary<string, string> Ordenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["id"] = "idNatureza",
        ["cfop"] = "CFOP",
        ["nome"] = "NATUREZA",
        ["descricao"] = "NATUREZA",
        ["status"] = "CASE WHEN Ativo = 'S' THEN 0 ELSE 1 END",
    };

    public async Task<PagedResult<Natureza>> ListarAsync(CadastroFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        string coluna = Ordenacao.TryGetValue(filtro.OrdenarPor, out var c) ? c : "NATUREZA";
        string direcao = filtro.Descendente ? "DESC" : "ASC";
        bool temTermo = !string.IsNullOrWhiteSpace(filtro.Termo);
        string where = temTermo ? "WHERE CFOP LIKE @termo OR NATUREZA LIKE @termo" : "";

        var par = new DynamicParameters();
        if (temTermo) par.Add("termo", $"%{filtro.Termo!.Trim()}%");
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string sql = $"""
            SELECT COUNT(*) FROM cad_naturezas {where};
            SELECT {Campos}, (Ativo = 'N') AS Riscado, '' AS Cor
            FROM cad_naturezas {where} ORDER BY {coluna} {direcao}, idNatureza {direcao} LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<Natureza>()).AsList();
        return new PagedResult<Natureza>(itens, total, pagina, tamanho);
    }

    public async Task<Natureza?> ObterPorIdAsync(int id, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.QuerySingleOrDefaultAsync<Natureza>(new CommandDefinition(
            $"SELECT {Campos}, 0 AS Riscado, '' AS Cor FROM cad_naturezas WHERE idNatureza = @id", new { id }, cancellationToken: ct));
    }

    public async Task<int> CriarAsync(Natureza item, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return (int)await cnn.ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO cad_naturezas (idUF, CFOP, NATUREZA, Observacao, CSOSN, ICMS, ISubst, Ativo, Estoque, Entrada, Saida, PIS, COFINS,
                IDTRANSCONTABIL, IDNATUREZA2, CONTROLAREMESSA, GERALOTE, Custo, Result, CReceber, CPagar)
            VALUES (@IdUf, @Cfop, @Nome, @Observacao, @Csosn, @Icms, @ISubst,
                    IF(@Ativo,'S','N'), IF(@Estoque,'S','N'), IF(@Entrada,'S','N'), IF(@Saida,'S','N'), IF(@Pis,'S','N'), IF(@Cofins,'S','N'),
                    @IdTransContabil, @IdNatureza2, IF(@ControlaRemessa,'S','N'), IF(@GeraLote,'S','N'),
                    IF(@Custo,'S','N'), IF(@Result,'S','N'), IF(@CReceber,'S','N'), IF(@CPagar,'S','N'));
            SELECT LAST_INSERT_ID();
            """, item, cancellationToken: ct));
    }

    public async Task<bool> AtualizarAsync(int id, Natureza item, CancellationToken ct = default)
    {
        var par = new DynamicParameters(item);
        par.Add("id", id);
        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            """
            UPDATE cad_naturezas SET idUF = @IdUf, CFOP = @Cfop, NATUREZA = @Nome, Observacao = @Observacao, CSOSN = @Csosn,
              ICMS = @Icms, ISubst = @ISubst, Ativo = IF(@Ativo,'S','N'), Estoque = IF(@Estoque,'S','N'),
              Entrada = IF(@Entrada,'S','N'), Saida = IF(@Saida,'S','N'), PIS = IF(@Pis,'S','N'), COFINS = IF(@Cofins,'S','N'),
              IDTRANSCONTABIL = @IdTransContabil, IDNATUREZA2 = @IdNatureza2,
              CONTROLAREMESSA = IF(@ControlaRemessa,'S','N'), GERALOTE = IF(@GeraLote,'S','N'),
              Custo = IF(@Custo,'S','N'), Result = IF(@Result,'S','N'), CReceber = IF(@CReceber,'S','N'), CPagar = IF(@CPagar,'S','N')
            WHERE idNatureza = @id
            """, par, cancellationToken: ct));
        return linhas > 0;
    }

    public async Task<bool> ExisteAsync(string cfop, string nome, int idExcluir, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS(SELECT 1 FROM cad_naturezas WHERE CFOP = @cfop AND NATUREZA = @nome AND idNatureza <> @idExcluir)",
            new { cfop = cfop.Trim(), nome = nome.Trim(), idExcluir }, cancellationToken: ct));
    }

    public async Task<bool> InativarAsync(int id, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE cad_naturezas SET Ativo = 'N' WHERE idNatureza = @id", new { id }, cancellationToken: ct));
        return linhas > 0;
    }
}
