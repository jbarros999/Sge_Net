using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Menu;

namespace SGe.Net.Infrastructure.Menu;

/// <summary>Lê a árvore de menu de _cad_telas + _cad_rotinas (grupos e rotinas na ordem do SGe).</summary>
public sealed class MenuRepository(string connectionString) : IMenuRepository
{
    private sealed class LinhaMenu
    {
        public string Chave { get; init; } = "";
        public string TelaDescricao { get; init; } = "";
        public int TelaOrdem { get; init; }
        public int? IdRotina { get; init; }
        public string RotinaDescricao { get; init; } = "";
        public int RotinaOrdem { get; init; }
    }

    public async Task<IReadOnlyList<GrupoMenu>> GruposAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT t.Chave AS Chave, COALESCE(t.Descricao,'') AS TelaDescricao, t.Ordem AS TelaOrdem,
                   r.idRotina AS IdRotina, COALESCE(r.Descricao,'') AS RotinaDescricao, COALESCE(r.Ordem,0) AS RotinaOrdem
            FROM _cad_telas t
            LEFT JOIN _cad_rotinas r ON r.idTela = t.idTela
            ORDER BY t.Ordem, r.Ordem
            """;

        await using var cnn = new MySqlConnection(connectionString);
        var linhas = await cnn.QueryAsync<LinhaMenu>(new CommandDefinition(sql, cancellationToken: ct));

        return linhas
            .GroupBy(l => new { l.Chave, l.TelaDescricao, l.TelaOrdem })
            .OrderBy(g => g.Key.TelaOrdem)
            .Select(g => new GrupoMenu(
                g.Key.Chave,
                g.Key.TelaDescricao,
                g.Key.TelaOrdem,
                g.Where(x => x.IdRotina.HasValue)
                    .Select(x => new ItemRotinaMenu(x.IdRotina!.Value, x.RotinaDescricao, x.RotinaOrdem))
                    .ToList()))
            .ToList();
    }
}
