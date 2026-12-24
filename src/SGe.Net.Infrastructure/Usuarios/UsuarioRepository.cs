using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Usuarios;

namespace SGe.Net.Infrastructure.Usuarios;

/// <summary>Acesso a cad_usuarios / _cad_acessos via Dapper (autenticação, CRUD e permissões).</summary>
public sealed class UsuarioRepository(string connectionString, IEmpresaAtual empresaAtual) : IUsuarioRepository
{
    // Whitelist de ordenação da lista (anti-injection): chave da API -> coluna real.
    private static readonly Dictionary<string, string> ColunasOrdenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["login"] = "u.LOGIN",
        ["status"] = "u.idStatus",
    };

    // ---------------------------------------------------------------- AUTENTICAÇÃO

    public async Task<UsuarioAutenticacao?> ObterParaAutenticacaoAsync(string login, int idEmpresa, CancellationToken ct = default)
    {
        const string sql = """
            SELECT u.idUsuario AS Id, COALESCE(u.idEmpresa,0) AS IdEmpresa,
                   COALESCE(u.LOGIN,'') AS Login, u.idStatus AS IdStatus,
                   COALESCE(u.Senha,'') AS SenhaLegado, COALESCE(u.SenhaHash,'') AS SenhaHash,
                   (u.AcessoTotal = 1) AS AcessoTotal
            FROM cad_usuarios u
            JOIN cad_empresas e ON e.idEmpresa = u.idEmpresa
            WHERE u.LOGIN = @login AND u.idEmpresa = @idEmpresa
            LIMIT 1
            """;
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.QuerySingleOrDefaultAsync<UsuarioAutenticacao>(
            new CommandDefinition(sql, new { login, idEmpresa }, cancellationToken: ct));
    }

    public async Task AtualizarSenhaHashAsync(int idUsuario, string hash, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE cad_usuarios SET SenhaHash = @hash WHERE idUsuario = @idUsuario",
            new { hash, idUsuario }, cancellationToken: ct));
    }

    // Permissões efetivas = união (OR) das flags de TODAS as rotinas dos grupos de acesso do usuário
    // (cad_usuario_grupoacesso → cad_grupoacesso_rotina). Grupos inativos não contam. O enforcement
    // ([ExigeRotina]) e o login continuam consumindo este resultado sem saber que vem de grupos.
    private const string SqlPermissoesEfetivas = """
        SELECT gr.idRotina AS IdRotina,
               MAX(gr.ACESSAR='S')   AS Acessar,  MAX(gr.Incluir='S')  AS Incluir,
               MAX(gr.Alterar='S')   AS Alterar,  MAX(gr.Excluir='S')  AS Excluir,
               MAX(gr.Consultar='S') AS Consultar, MAX(gr.Imprimir='S') AS Imprimir
        FROM cad_usuario_grupoacesso ug
        JOIN cad_grupoacesso g       ON g.idGrupoAcesso = ug.idGrupoAcesso AND g.idStatus = 1
        JOIN cad_grupoacesso_rotina gr ON gr.idGrupoAcesso = ug.idGrupoAcesso
        WHERE ug.idUsuario = @idUsuario
        GROUP BY gr.idRotina
        """;

    public async Task<IReadOnlyList<PermissaoRotina>> PermissoesAsync(int idUsuario, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        var itens = await cnn.QueryAsync<PermissaoRotina>(new CommandDefinition(SqlPermissoesEfetivas, new { idUsuario }, cancellationToken: ct));
        return itens.AsList();
    }

    public async Task<AcessoUsuario> ObterAcessoAsync(int idUsuario, CancellationToken ct = default)
    {
        string sql = $"""
            SELECT COALESCE(MAX(AcessoTotal),0) = 1 FROM cad_usuarios WHERE idUsuario = @idUsuario;
            {SqlPermissoesEfetivas};
            """;
        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, new { idUsuario }, cancellationToken: ct));
        bool acessoTotal = await multi.ReadSingleAsync<bool>();
        var permissoes = (await multi.ReadAsync<PermissaoRotina>()).AsList();
        return new AcessoUsuario(acessoTotal, permissoes);
    }

    // ---------------------------------------------------------------- CADASTRO (CRUD)

    public Task<PagedResult<UsuarioListItem>> ListarAsync(UsuarioFiltro filtro, CancellationToken ct = default) =>
        ListarPorEscopoAsync(filtro, semEmpresa: false, ct);

    public Task<PagedResult<UsuarioListItem>> ListarSemEmpresaAsync(UsuarioFiltro filtro, CancellationToken ct = default) =>
        ListarPorEscopoAsync(filtro, semEmpresa: true, ct);

    private async Task<PagedResult<UsuarioListItem>> ListarPorEscopoAsync(
        UsuarioFiltro filtro, bool semEmpresa, CancellationToken ct)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;

        string coluna = ColunasOrdenacao.TryGetValue(filtro.OrdenarPor, out var c) ? c : "u.LOGIN";
        string direcao = filtro.Descendente ? "DESC" : "ASC";

        bool temTermo = !string.IsNullOrWhiteSpace(filtro.Termo);
        string where = semEmpresa
            ? "WHERE COALESCE(u.idEmpresa, 0) = 0"
            : "WHERE u.idEmpresa = @idEmpresa";
        if (temTermo) where += " AND u.LOGIN LIKE @termo";

        var par = new DynamicParameters();
        if (!semEmpresa) par.Add("idEmpresa", empresaAtual.IdEmpresa);
        if (temTermo) par.Add("termo", $"%{filtro.Termo!.Trim()}%");
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string sql = $"""
            SELECT COUNT(*) FROM cad_usuarios u {where};
            SELECT u.idUsuario AS Id, COALESCE(u.LOGIN,'') AS Login,
                   COALESCE(s.Descricao,'') AS StatusDescricao,
                   COALESCE(cat.DESCRICAO,'') AS CategoriaDescricao,
                   (u.AcessoTotal = 1) AS AcessoTotal,
                   (u.idStatus <> 82) AS Ativo
            FROM cad_usuarios u
            LEFT JOIN cad_status s ON s.idStatus = u.idStatus
            LEFT JOIN cad_categorias cat ON cat.idCategoria = u.idCategoria
            {where}
            ORDER BY {coluna} {direcao}, u.idUsuario {direcao}
            LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));

        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<UsuarioListItem>()).AsList();
        return new PagedResult<UsuarioListItem>(itens, total, pagina, tamanho);
    }

    public Task<UsuarioDetalhe?> ObterAsync(int id, CancellationToken ct = default) =>
        ObterPorEscopoAsync(id, semEmpresa: false, ct);

    public Task<UsuarioDetalhe?> ObterSemEmpresaAsync(int id, CancellationToken ct = default) =>
        ObterPorEscopoAsync(id, semEmpresa: true, ct);

    private async Task<UsuarioDetalhe?> ObterPorEscopoAsync(int id, bool semEmpresa, CancellationToken ct)
    {
        string escopoEmpresa = semEmpresa
            ? "COALESCE(u.idEmpresa, 0) = 0"
            : "u.idEmpresa = @idEmpresa";
        string sql = $"""
            SELECT u.idUsuario AS Id, COALESCE(u.idEmpresa,0) AS IdEmpresa,
                   COALESCE(e.RAZAOSOCIAL,'') AS EmpresaNome, COALESCE(u.LOGIN,'') AS Login,
                   u.idStatus AS IdStatus, u.idCategoria AS IdCategoria, (u.AcessoTotal = 1) AS AcessoTotal
            FROM cad_usuarios u
            LEFT JOIN cad_empresas e ON e.idEmpresa = u.idEmpresa
            WHERE u.idUsuario = @id AND {escopoEmpresa}
            """;
        var parametros = new DynamicParameters();
        parametros.Add("id", id);
        if (!semEmpresa) parametros.Add("idEmpresa", empresaAtual.IdEmpresa);
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.QuerySingleOrDefaultAsync<UsuarioDetalhe>(
            new CommandDefinition(sql, parametros, cancellationToken: ct));
    }

    public async Task<int> CriarAsync(UsuarioGravacao u, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO cad_usuarios
                (idCorrentista, idEmpresa, idStatus, idCategoria, idGUID, LOGIN, Senha, SenhaHash, AcessoTotal, DataCadastro)
            VALUES
                (@IdCorrentista, @IdEmpresa, @IdStatus, @IdCategoria, UUID(), @Login, '', @SenhaHash, @AcessoTotal, @dataCadastro);
            SELECT LAST_INSERT_ID();
            """;
        var par = new DynamicParameters();
        par.Add("IdCorrentista", u.IdCorrentista);
        par.Add("IdEmpresa", empresaAtual.IdEmpresa);
        par.Add("IdStatus", u.IdStatus > 0 ? u.IdStatus : UsuarioGravacao.StatusAtivo);
        par.Add("IdCategoria", u.IdCategoria);
        par.Add("Login", u.Login);
        par.Add("SenhaHash", u.SenhaHash ?? "");
        par.Add("AcessoTotal", u.AcessoTotal ? 1 : 0);
        par.Add("dataCadastro", DateTimeOffset.Now.ToUnixTimeSeconds());

        await using var cnn = new MySqlConnection(connectionString);
        long id = await cnn.ExecuteScalarAsync<long>(new CommandDefinition(sql, par, cancellationToken: ct));
        return (int)id;
    }

    public async Task<bool> AtualizarAsync(int id, UsuarioGravacao u, CancellationToken ct = default)
    {
        // SenhaHash só é regravado quando informado (null = mantém a senha atual).
        string setSenha = u.SenhaHash is null ? "" : ", SenhaHash = @SenhaHash";

        string sql = $"""
            UPDATE cad_usuarios SET
                LOGIN = @Login, idStatus = @IdStatus, idCategoria = @IdCategoria,
                DataAlteracao = @dataAlteracao{setSenha}
            WHERE idUsuario = @id AND idEmpresa = @idEmpresa
            """;
        var par = new DynamicParameters();
        par.Add("id", id);
        par.Add("idEmpresa", empresaAtual.IdEmpresa);
        par.Add("Login", u.Login);
        par.Add("IdStatus", u.IdStatus > 0 ? u.IdStatus : UsuarioGravacao.StatusAtivo);
        par.Add("IdCategoria", u.IdCategoria);
        par.Add("dataAlteracao", DateTimeOffset.Now.ToUnixTimeSeconds());
        if (u.SenhaHash is not null) par.Add("SenhaHash", u.SenhaHash);

        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        return linhas > 0;
    }

    public async Task<bool> DefinirAcessoTotalAsync(int id, bool acessoTotal, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE cad_usuarios SET AcessoTotal = @acessoTotal, DataAlteracao = @data WHERE idUsuario = @id AND idEmpresa = @idEmpresa",
            new { acessoTotal = acessoTotal ? 1 : 0, data = DateTimeOffset.Now.ToUnixTimeSeconds(), id, idEmpresa = empresaAtual.IdEmpresa },
            cancellationToken: ct));
        return linhas > 0;
    }

    public async Task<bool> DefinirEmpresaAsync(int id, int idEmpresa, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition("""
            UPDATE cad_usuarios
            SET idEmpresa = @idEmpresa, DataAlteracao = @data
            WHERE idUsuario = @id
              AND (cad_usuarios.idEmpresa = @empresaAtual OR COALESCE(cad_usuarios.idEmpresa, 0) = 0)
              AND EXISTS (SELECT 1 FROM cad_empresas e WHERE e.idEmpresa = @idEmpresa)
            """, new { id, idEmpresa, empresaAtual = empresaAtual.IdEmpresa, data = DateTimeOffset.Now.ToUnixTimeSeconds() },
            cancellationToken: ct));
        return linhas > 0;
    }

    public async Task<bool> InativarAsync(int id, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE cad_usuarios SET idStatus = @inativo, DataAlteracao = @data WHERE idUsuario = @id AND idEmpresa = @idEmpresa",
            new { inativo = UsuarioGravacao.StatusInativo, data = DateTimeOffset.Now.ToUnixTimeSeconds(), id, idEmpresa = empresaAtual.IdEmpresa },
            cancellationToken: ct));
        return linhas > 0;
    }

    public async Task<bool> LoginExisteAsync(string login, int? idExcluir = null, CancellationToken ct = default)
    {
        string sql = "SELECT COUNT(*) FROM cad_usuarios WHERE LOGIN = @login"
            + (idExcluir.HasValue ? " AND idUsuario <> @idExcluir" : "");
        await using var cnn = new MySqlConnection(connectionString);
        int n = await cnn.ExecuteScalarAsync<int>(new CommandDefinition(
            sql, new { login, idExcluir }, cancellationToken: ct));
        return n > 0;
    }
}
