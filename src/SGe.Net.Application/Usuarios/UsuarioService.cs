using SGe.Net.Application.Auth;
using SGe.Net.Application.Common;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Usuarios;

namespace SGe.Net.Application.Usuarios;

/// <summary>Use cases do cadastro de usuários (CRUD). Senha gravada só como hash PBKDF2.</summary>
public sealed class UsuarioService(IUsuarioRepository repositorio, ISenhaHasher hasher)
{
    public async Task<PagedResult<UsuarioListItemDto>> ListarAsync(UsuarioFiltro filtro, CancellationToken ct = default)
    {
        PagedResult<UsuarioListItem> page = await repositorio.ListarAsync(filtro, ct);
        return ParaDto(page);
    }

    public async Task<PagedResult<UsuarioListItemDto>> ListarSemEmpresaAsync(UsuarioFiltro filtro, CancellationToken ct = default) =>
        ParaDto(await repositorio.ListarSemEmpresaAsync(filtro, ct));

    public async Task<UsuarioDetalheDto?> ObterAsync(int id, CancellationToken ct = default)
    {
        UsuarioDetalhe? u = await repositorio.ObterAsync(id, ct);
        return u is null ? null
            : new UsuarioDetalheDto(u.Id, u.Login, u.IdStatus, u.IdCategoria, u.IdEmpresa, u.EmpresaNome, u.AcessoTotal);
    }

    public async Task<UsuarioDetalheDto?> ObterSemEmpresaAsync(int id, CancellationToken ct = default)
    {
        UsuarioDetalhe? u = await repositorio.ObterSemEmpresaAsync(id, ct);
        return u is null ? null
            : new UsuarioDetalheDto(u.Id, u.Login, u.IdStatus, u.IdCategoria, u.IdEmpresa, u.EmpresaNome, u.AcessoTotal);
    }

    public async Task<UsuarioDetalheDto> CriarAsync(UsuarioInputDto dto, CancellationToken ct = default)
    {
        await ValidarAsync(dto, null, exigeSenha: true, ct);
        var gravacao = ParaGravacao(dto, criando: true);
        int id = await repositorio.CriarAsync(gravacao, ct);
        return (await ObterAsync(id, ct))!;
    }

    public async Task<UsuarioDetalheDto?> AtualizarAsync(int id, UsuarioInputDto dto, CancellationToken ct = default)
    {
        await ValidarAsync(dto, id, exigeSenha: false, ct);
        var gravacao = ParaGravacao(dto, criando: false);
        bool ok = await repositorio.AtualizarAsync(id, gravacao, ct);
        return ok ? await ObterAsync(id, ct) : null;
    }

    public Task<bool> InativarAsync(int id, CancellationToken ct = default) => repositorio.InativarAsync(id, ct);

    public Task<bool> DefinirAcessoTotalAsync(int id, bool acessoTotal, CancellationToken ct = default) =>
        repositorio.DefinirAcessoTotalAsync(id, acessoTotal, ct);

    public Task<bool> DefinirEmpresaAsync(int id, int idEmpresa, CancellationToken ct = default)
    {
        if (idEmpresa <= 0)
            throw new ValidacaoException(new[] { "Selecione uma empresa válida." });
        return repositorio.DefinirEmpresaAsync(id, idEmpresa, ct);
    }

    private UsuarioGravacao ParaGravacao(UsuarioInputDto d, bool criando)
    {
        // Senha só vira hash quando informada. Em edição, null = mantém a atual.
        string? hash = string.IsNullOrEmpty(d.Senha) ? null : hasher.Hash(d.Senha);
        return new UsuarioGravacao
        {
            Login = d.Login.Trim(),
            SenhaHash = hash,
            IdStatus = d.IdStatus,
            IdCategoria = d.IdCategoria,
            IdCorrentista = 0,
            // AcessoTotal não pode ser alterado pelos CRUD comuns de usuário.
            // Ele só é modificado pelo endpoint administrativo dedicado.
            AcessoTotal = false,
        };
    }

    private static PagedResult<UsuarioListItemDto> ParaDto(PagedResult<UsuarioListItem> page)
    {
        var itens = page.Itens
            .Select(u => new UsuarioListItemDto(u.Id, u.Login, u.StatusDescricao, u.CategoriaDescricao, u.AcessoTotal, u.Ativo))
            .ToList();
        return new PagedResult<UsuarioListItemDto>(itens, page.Total, page.Pagina, page.Tamanho);
    }

    private async Task ValidarAsync(UsuarioInputDto d, int? id, bool exigeSenha, CancellationToken ct)
    {
        var erros = new List<string>();
        if (string.IsNullOrWhiteSpace(d.Login))
            erros.Add("O login é obrigatório.");
        else if (await repositorio.LoginExisteAsync(d.Login.Trim(), id, ct))
            erros.Add("Já existe um usuário com esse login.");

        if (exigeSenha && string.IsNullOrEmpty(d.Senha))
            erros.Add("A senha é obrigatória.");

        if (erros.Count > 0)
            throw new ValidacaoException(erros);
    }
}
