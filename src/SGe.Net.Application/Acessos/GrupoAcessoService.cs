using SGe.Net.Domain.Acessos;
using SGe.Net.Domain.Menu;

namespace SGe.Net.Application.Acessos;

/// <summary>
/// Use cases dos grupos de acesso (perfis). Monta a grade telas→rotinas reusando o menu data-driven
/// (_cad_telas/_cad_rotinas) e faz o merge com os flags atuais do grupo; grava de volta. Também resolve
/// a associação usuário↔grupos.
/// </summary>
public sealed class GrupoAcessoService(IGrupoAcessoRepository repo, IMenuRepository menu)
{
    /// <summary>Rotinas legadas FORA DE ESCOPO da web (não migradas) — omitidas da grade de permissões:
    /// 94 Estilo Visual, 95 Impressoras, 97 Inicialização do Sistema, 121 PdaNet.</summary>
    private static readonly HashSet<int> ForaDeEscopo = [94, 95, 97, 121];

    public Task<IReadOnlyList<GrupoAcessoListItem>> ListarAsync(CancellationToken ct = default) => repo.ListarAsync(ct);

    /// <summary>Grade de edição. id=0 → grupo novo (grade zerada). Telas sem rotina (após excluir as
    /// rotinas fora de escopo) são omitidas.</summary>
    public async Task<GrupoAcessoGradeDto> ObterGradeAsync(int id, CancellationToken ct = default)
    {
        IReadOnlyList<GrupoMenu> grupos = await menu.GruposAsync(ct);
        GrupoAcessoHeader? header = id > 0 ? await repo.ObterAsync(id, ct) : null;
        IReadOnlyList<GrupoRotinaFlags> rotinas = id > 0 ? await repo.RotinasAsync(id, ct) : [];
        var porRotina = rotinas.ToDictionary(r => r.IdRotina);

        var telas = grupos
            .Select(g => new
            {
                g,
                rotinas = g.Rotinas.Where(r => !ForaDeEscopo.Contains(r.IdRotina)).Select(r =>
                {
                    porRotina.TryGetValue(r.IdRotina, out var p);
                    return new RotinaFlagDto(r.IdRotina, r.Descricao, r.Ordem,
                        p?.Acessar ?? false, p?.Incluir ?? false, p?.Alterar ?? false,
                        p?.Excluir ?? false, p?.Consultar ?? false, p?.Imprimir ?? false);
                }).ToList(),
            })
            .Where(x => x.rotinas.Count > 0)
            .Select(x => new TelaGradeDto(x.g.Chave, x.g.Descricao, x.g.Ordem, x.rotinas))
            .ToList();

        return new GrupoAcessoGradeDto(
            header?.Id ?? 0, header?.Area ?? "", header?.Nome ?? "", header?.Descricao ?? "",
            header?.IdStatus ?? 1, telas);
    }

    public Task<int> CriarAsync(GrupoAcessoInputDto dto, CancellationToken ct = default) =>
        repo.CriarAsync(Mapear(dto), ct);

    public Task<bool> AtualizarAsync(int id, GrupoAcessoInputDto dto, CancellationToken ct = default) =>
        repo.AtualizarAsync(id, Mapear(dto), ct);

    public Task<bool> InativarAsync(int id, CancellationToken ct = default) => repo.InativarAsync(id, ct);

    public Task<IReadOnlyList<int>> GruposDoUsuarioAsync(int idUsuario, CancellationToken ct = default) =>
        repo.GruposDoUsuarioAsync(idUsuario, ct);

    public Task SalvarGruposDoUsuarioAsync(int idUsuario, IReadOnlyList<int> idGrupos, CancellationToken ct = default) =>
        repo.SalvarGruposDoUsuarioAsync(idUsuario, idGrupos, ct);

    private static GrupoAcessoGravacao Mapear(GrupoAcessoInputDto dto) => new(
        dto.Area?.Trim() ?? "", dto.Nome?.Trim() ?? "", dto.Descricao?.Trim() ?? "", dto.IdStatus,
        dto.Rotinas.Select(r => new GrupoRotinaFlags
        {
            IdRotina = r.IdRotina,
            Acessar = r.Acessar,
            Incluir = r.Incluir,
            Alterar = r.Alterar,
            Excluir = r.Excluir,
            Consultar = r.Consultar,
            Imprimir = r.Imprimir,
        }).ToList());
}
