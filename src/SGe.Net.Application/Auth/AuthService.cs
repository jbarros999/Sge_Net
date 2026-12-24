using SGe.Net.Domain.Usuarios;
using SGe.Net.Application.Common;

namespace SGe.Net.Application.Auth;

/// <summary>
/// Autenticação contra cad_usuarios. Compatível com a senha legada (texto puro) e com
/// upgrade transparente: no primeiro login válido sem hash, grava o PBKDF2 e passa a usá-lo.
/// </summary>
public sealed class AuthService(IUsuarioRepository repositorio, ISenhaHasher hasher)
{
    /// <summary>Valida credenciais. Retorna null se inválidas; senão usuário + permissões.</summary>
    public async Task<LoginResultado?> LoginAsync(LoginRequest req, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.Login) || string.IsNullOrEmpty(req.Senha) || req.IdEmpresa <= 0)
            return null;

        UsuarioAutenticacao? u = await repositorio.ObterParaAutenticacaoAsync(req.Login.Trim(), req.IdEmpresa, ct);
        if (u is null)
            return null;
        if (u.IdEmpresa != req.IdEmpresa)
            return null;
        if (u.IdStatus == UsuarioGravacao.StatusInativo)
            return null;

        bool ok;
        if (!string.IsNullOrEmpty(u.SenhaHash))
        {
            // Já migrado: valida pelo hash moderno.
            ok = hasher.Verificar(req.Senha, u.SenhaHash);
        }
        else
        {
            // Legado (texto puro). Em acerto, faz o upgrade transparente para PBKDF2.
            ok = string.Equals(req.Senha, u.SenhaLegado, StringComparison.Ordinal);
            if (ok)
                await repositorio.AtualizarSenhaHashAsync(u.Id, hasher.Hash(req.Senha), ct);
        }

        if (!ok)
            return null;

        var permissoes = await repositorio.PermissoesAsync(u.Id, ct);
        bool acessoTotal = u.AcessoTotal; // admin (cad_usuarios.AcessoTotal); demais: só o liberado em _cad_acessos

        var dtos = permissoes.Select(p => new PermissaoDto(
            p.IdRotina, p.Acessar, p.Incluir, p.Alterar, p.Excluir, p.Consultar, p.Imprimir)).ToList();

        return new LoginResultado(new UsuarioDto(u.Id, u.Login, u.IdEmpresa), acessoTotal, dtos);
    }

    public async Task<bool> AlterarSenhaAsync(
        string login,
        int idEmpresa,
        AlterarSenhaRequest req,
        CancellationToken ct = default)
    {
        var erros = new List<string>();
        if (string.IsNullOrEmpty(req.SenhaAtual))
            erros.Add("Informe a senha atual.");
        if (string.IsNullOrEmpty(req.NovaSenha))
            erros.Add("Informe a nova senha.");
        if (!string.Equals(req.NovaSenha, req.ConfirmarNovaSenha, StringComparison.Ordinal))
            erros.Add("A confirmação da nova senha não confere.");
        if (erros.Count > 0)
            throw new ValidacaoException(erros);

        UsuarioAutenticacao? usuario = await repositorio.ObterParaAutenticacaoAsync(login, idEmpresa, ct);
        if (usuario is null || usuario.IdEmpresa != idEmpresa || usuario.IdStatus == UsuarioGravacao.StatusInativo)
            return false;

        bool senhaAtualValida = !string.IsNullOrEmpty(usuario.SenhaHash)
            ? hasher.Verificar(req.SenhaAtual, usuario.SenhaHash)
            : string.Equals(req.SenhaAtual, usuario.SenhaLegado, StringComparison.Ordinal);
        if (!senhaAtualValida)
            return false;

        await repositorio.AtualizarSenhaHashAsync(usuario.Id, hasher.Hash(req.NovaSenha), ct);
        return true;
    }
}
