using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Acessos;

namespace SGe.Net.Infrastructure.Acessos;

/// <summary>
/// Acesso a cad_grupoacesso / cad_grupoacesso_rotina / cad_usuario_grupoacesso (Dapper). Grupo = perfil
/// parametrizável (telas × 6 flags). Persistência master-detail: upsert do cabeçalho + DELETE-tudo e
/// reinsert das rotinas marcadas, espelhando o padrão das demais telas master-detail.
/// </summary>
public sealed class GrupoAcessoRepository(string connectionString) : IGrupoAcessoRepository
{
    private const int Ativo = 1, Inativo = 2;

    public async Task<IReadOnlyList<GrupoAcessoListItem>> ListarAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT g.idGrupoAcesso AS Id, g.Area, g.Nome, COALESCE(g.Descricao,'') AS Descricao,
                   (g.idStatus = 1) AS Ativo,
                   (SELECT COUNT(*) FROM cad_grupoacesso_rotina r WHERE r.idGrupoAcesso = g.idGrupoAcesso) AS QtdRotinas,
                   (SELECT COUNT(*) FROM cad_usuario_grupoacesso u WHERE u.idGrupoAcesso = g.idGrupoAcesso) AS QtdUsuarios
            FROM cad_grupoacesso g
            ORDER BY g.Area, g.Nome
            """;
        await using var cnn = new MySqlConnection(connectionString);
        return (await cnn.QueryAsync<GrupoAcessoListItem>(new CommandDefinition(sql, cancellationToken: ct))).AsList();
    }

    public async Task<GrupoAcessoHeader?> ObterAsync(int id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT idGrupoAcesso AS Id, Area, Nome, COALESCE(Descricao,'') AS Descricao, idStatus AS IdStatus
            FROM cad_grupoacesso WHERE idGrupoAcesso = @id
            """;
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.QuerySingleOrDefaultAsync<GrupoAcessoHeader>(new CommandDefinition(sql, new { id }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<GrupoRotinaFlags>> RotinasAsync(int idGrupo, CancellationToken ct = default)
    {
        const string sql = """
            SELECT idRotina AS IdRotina, (ACESSAR='S') AS Acessar, (Incluir='S') AS Incluir,
                   (Alterar='S') AS Alterar, (Excluir='S') AS Excluir,
                   (Consultar='S') AS Consultar, (Imprimir='S') AS Imprimir
            FROM cad_grupoacesso_rotina WHERE idGrupoAcesso = @idGrupo
            """;
        await using var cnn = new MySqlConnection(connectionString);
        return (await cnn.QueryAsync<GrupoRotinaFlags>(new CommandDefinition(sql, new { idGrupo }, cancellationToken: ct))).AsList();
    }

    public async Task<int> CriarAsync(GrupoAcessoGravacao g, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        const string ins = """
            INSERT INTO cad_grupoacesso (idStatus, Area, Nome, Descricao, DataCadastro)
            VALUES (@IdStatus, @Area, @Nome, @Descricao, @data);
            SELECT LAST_INSERT_ID();
            """;
        int id = (int)await cnn.ExecuteScalarAsync<long>(new CommandDefinition(ins, new
        {
            IdStatus = g.IdStatus > 0 ? g.IdStatus : Ativo,
            g.Area,
            g.Nome,
            g.Descricao,
            data = DateTimeOffset.Now.ToUnixTimeSeconds(),
        }, tx, cancellationToken: ct));

        await GravarRotinasAsync(cnn, tx, id, g.Rotinas, ct);
        await tx.CommitAsync(ct);
        return id;
    }

    public async Task<bool> AtualizarAsync(int id, GrupoAcessoGravacao g, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        int linhas = await cnn.ExecuteAsync(new CommandDefinition("""
            UPDATE cad_grupoacesso SET idStatus=@IdStatus, Area=@Area, Nome=@Nome, Descricao=@Descricao
            WHERE idGrupoAcesso=@id
            """, new { id, IdStatus = g.IdStatus > 0 ? g.IdStatus : Ativo, g.Area, g.Nome, g.Descricao }, tx, cancellationToken: ct));
        if (linhas == 0) { await tx.RollbackAsync(ct); return false; }

        await cnn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM cad_grupoacesso_rotina WHERE idGrupoAcesso=@id", new { id }, tx, cancellationToken: ct));
        await GravarRotinasAsync(cnn, tx, id, g.Rotinas, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    private static async Task GravarRotinasAsync(
        MySqlConnection cnn, System.Data.Common.DbTransaction tx, int idGrupo,
        IReadOnlyList<GrupoRotinaFlags> rotinas, CancellationToken ct)
    {
        // Só grava a rotina que tem ao menos uma ação marcada (idempotente; flags falsas não viram linha).
        var marcadas = rotinas
            .Where(r => r.Acessar || r.Incluir || r.Alterar || r.Excluir || r.Consultar || r.Imprimir)
            .Select(r => new
            {
                idGrupo,
                r.IdRotina,
                Acessar = r.Acessar ? "S" : "N",
                Incluir = r.Incluir ? "S" : "N",
                Alterar = r.Alterar ? "S" : "N",
                Excluir = r.Excluir ? "S" : "N",
                Consultar = r.Consultar ? "S" : "N",
                Imprimir = r.Imprimir ? "S" : "N",
            })
            .ToList();
        if (marcadas.Count == 0) return;
        await cnn.ExecuteAsync(new CommandDefinition("""
            INSERT INTO cad_grupoacesso_rotina (idGrupoAcesso, idRotina, ACESSAR, Incluir, Alterar, Excluir, Consultar, Imprimir)
            VALUES (@idGrupo, @IdRotina, @Acessar, @Incluir, @Alterar, @Excluir, @Consultar, @Imprimir)
            """, marcadas, tx, cancellationToken: ct));
    }

    public async Task<bool> InativarAsync(int id, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE cad_grupoacesso SET idStatus=@inativo WHERE idGrupoAcesso=@id",
            new { inativo = Inativo, id }, cancellationToken: ct));
        return linhas > 0;
    }

    public async Task<IReadOnlyList<int>> GruposDoUsuarioAsync(int idUsuario, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return (await cnn.QueryAsync<int>(new CommandDefinition(
            "SELECT idGrupoAcesso FROM cad_usuario_grupoacesso WHERE idUsuario=@idUsuario",
            new { idUsuario }, cancellationToken: ct))).AsList();
    }

    public async Task SalvarGruposDoUsuarioAsync(int idUsuario, IReadOnlyList<int> idGrupos, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        await cnn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM cad_usuario_grupoacesso WHERE idUsuario=@idUsuario", new { idUsuario }, tx, cancellationToken: ct));
        var distintos = idGrupos.Distinct().Select(g => new { idUsuario, idGrupoAcesso = g }).ToList();
        if (distintos.Count > 0)
            await cnn.ExecuteAsync(new CommandDefinition(
                "INSERT INTO cad_usuario_grupoacesso (idUsuario, idGrupoAcesso) VALUES (@idUsuario, @idGrupoAcesso)",
                distintos, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
    }
}
