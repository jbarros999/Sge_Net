namespace SGe.Net.Application.Usuarios;

/// <summary>Linha da lista de usuários.</summary>
public sealed record UsuarioListItemDto(
    int Id, string Login, string StatusDescricao, string CategoriaDescricao, bool AcessoTotal, bool Ativo);

/// <summary>Detalhe de um usuário para edição (nunca devolve senha).</summary>
public sealed record UsuarioDetalheDto(
    int Id, string Login, int IdStatus, int IdCategoria, int IdEmpresa, string EmpresaNome, bool AcessoTotal);

/// <summary>Entrada de criação/edição. Senha vazia/null = mantém a atual (na edição).</summary>
public sealed record UsuarioInputDto(
    string Login,
    string? Senha,
    int IdStatus,
    int IdCategoria,
    bool AcessoTotal);

/// <summary>Alteração administrativa da flag de acesso total de um usuário.</summary>
public sealed record UsuarioAcessoTotalDto(bool AcessoTotal);

public sealed record UsuarioEmpresaDto(int IdEmpresa);
