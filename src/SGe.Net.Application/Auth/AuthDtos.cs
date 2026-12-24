namespace SGe.Net.Application.Auth;

public sealed record LoginRequest(string Login, string Senha, int IdEmpresa);

public sealed record AlterarSenhaRequest(
    string SenhaAtual,
    string NovaSenha,
    string ConfirmarNovaSenha);

/// <summary>Permissão por rotina exposta ao front (gating de menu e botões).</summary>
public sealed record PermissaoDto(
    int IdRotina, bool Acessar, bool Incluir, bool Alterar, bool Excluir, bool Consultar, bool Imprimir);

public sealed record UsuarioDto(int Id, string Login, int IdEmpresa);

/// <summary>
/// Resultado da autenticação (sem o token — o token é gerado na camada Api).
/// <see cref="AcessoTotal"/> = usuário sem permissões configuradas em _cad_acessos
/// (política interina: não-configurado = libera tudo).
/// </summary>
public sealed record LoginResultado(UsuarioDto Usuario, bool AcessoTotal, IReadOnlyList<PermissaoDto> Permissoes);
