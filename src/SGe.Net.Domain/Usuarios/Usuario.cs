using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Usuarios;

/// <summary>Usuário autenticado (espelho parcial de cad_usuarios).</summary>
public sealed record Usuario(int Id, string Login);

/// <summary>Dados de cad_usuarios usados na autenticação (inclui senha legada + hash novo).</summary>
public sealed record UsuarioAutenticacao
{
    public int Id { get; init; }
    public int IdEmpresa { get; init; }
    public string Login { get; init; } = "";
    public int IdStatus { get; init; }
    /// <summary>Senha em texto puro do legado (compatibilidade — fallback até ter hash).</summary>
    public string SenhaLegado { get; init; } = "";
    /// <summary>Hash moderno (PBKDF2). Vazio enquanto não migrado.</summary>
    public string SenhaHash { get; init; } = "";
    /// <summary>Admin: vê tudo (cad_usuarios.AcessoTotal). Demais usuários: só o liberado em _cad_acessos.</summary>
    public bool AcessoTotal { get; init; }
}

/// <summary>Acesso efetivo de um usuário: flag de admin + permissões por rotina (p/ enforcement na API).</summary>
public sealed record AcessoUsuario(bool AcessoTotal, IReadOnlyList<PermissaoRotina> Permissoes);

/// <summary>Permissão de uma rotina para o usuário (espelha uma linha de _cad_acessos).</summary>
public sealed record PermissaoRotina
{
    public int IdRotina { get; init; }
    public bool Acessar { get; init; }
    public bool Incluir { get; init; }
    public bool Alterar { get; init; }
    public bool Excluir { get; init; }
    public bool Consultar { get; init; }
    public bool Imprimir { get; init; }
}

/// <summary>
/// Linha da lista de usuários (com descrições de status/categoria já resolvidas).
/// Init-props (não posicional): o Dapper coage tinyint/smallint/bool-expr e o record posicional quebra.
/// </summary>
public sealed record UsuarioListItem
{
    public int Id { get; init; }
    public string Login { get; init; } = "";
    public string StatusDescricao { get; init; } = "";
    public string CategoriaDescricao { get; init; } = "";
    public bool AcessoTotal { get; init; }
    public bool Ativo { get; init; }
}

/// <summary>Detalhe de um usuário para edição (sem senha — nunca trafega de volta).</summary>
public sealed record UsuarioDetalhe
{
    public int Id { get; init; }
    public int IdEmpresa { get; init; }
    public string EmpresaNome { get; init; } = "";
    public string Login { get; init; } = "";
    public int IdStatus { get; init; }
    public int IdCategoria { get; init; }
    public int IdCorrentista { get; init; }
    public bool AcessoTotal { get; init; }
}

/// <summary>Dados de gravação de um usuário. <see cref="SenhaHash"/> null = não alterar (edição).</summary>
public sealed record UsuarioGravacao
{
    public string Login { get; init; } = "";
    public string? SenhaHash { get; init; }
    public int IdStatus { get; init; }
    public int IdCategoria { get; init; }
    public int IdCorrentista { get; init; }
    public bool AcessoTotal { get; init; }

    /// <summary>Status da rotina Usuário (48): 81 = Ativo, 82 = Inativo (soft-delete).</summary>
    public const int StatusAtivo = 81;
    public const int StatusInativo = 82;
}

/// <summary>Critérios da lista de usuários (busca + sort + paginação).</summary>
public sealed record UsuarioFiltro(
    string? Termo = null,
    string OrdenarPor = "login",
    bool Descendente = false,
    int Pagina = 1,
    int Tamanho = 50);

public interface IUsuarioRepository
{
    /// <summary>Dados de autenticação por login (null se não existe). Case-insensitive no LOGIN.</summary>
    Task<UsuarioAutenticacao?> ObterParaAutenticacaoAsync(string login, int idEmpresa, CancellationToken ct = default);

    /// <summary>Grava o hash moderno (upgrade transparente após login com senha legada).</summary>
    Task AtualizarSenhaHashAsync(int idUsuario, string hash, CancellationToken ct = default);

    /// <summary>Permissões do usuário (_cad_acessos). Vazio = nenhuma configurada.</summary>
    Task<IReadOnlyList<PermissaoRotina>> PermissoesAsync(int idUsuario, CancellationToken ct = default);

    /// <summary>Acesso efetivo por id (flag admin + permissões) — usado no enforcement por-rotina da API.</summary>
    Task<AcessoUsuario> ObterAcessoAsync(int idUsuario, CancellationToken ct = default);

    // --- Cadastro de usuários ---
    Task<PagedResult<UsuarioListItem>> ListarAsync(UsuarioFiltro filtro, CancellationToken ct = default);
    Task<PagedResult<UsuarioListItem>> ListarSemEmpresaAsync(UsuarioFiltro filtro, CancellationToken ct = default);
    Task<UsuarioDetalhe?> ObterAsync(int id, CancellationToken ct = default);
    Task<UsuarioDetalhe?> ObterSemEmpresaAsync(int id, CancellationToken ct = default);
    Task<int> CriarAsync(UsuarioGravacao usuario, CancellationToken ct = default);
    Task<bool> AtualizarAsync(int id, UsuarioGravacao usuario, CancellationToken ct = default);
    /// <summary>Alteração restrita a administradores: concede ou remove acesso total.</summary>
    Task<bool> DefinirAcessoTotalAsync(int id, bool acessoTotal, CancellationToken ct = default);
    Task<bool> DefinirEmpresaAsync(int id, int idEmpresa, CancellationToken ct = default);
    /// <summary>Inativa (soft-delete): idStatus = 82. False se o id não existe.</summary>
    Task<bool> InativarAsync(int id, CancellationToken ct = default);
    /// <summary>True se já existe outro usuário com esse LOGIN (idExcluir ignora o próprio na edição).</summary>
    Task<bool> LoginExisteAsync(string login, int? idExcluir = null, CancellationToken ct = default);
}
