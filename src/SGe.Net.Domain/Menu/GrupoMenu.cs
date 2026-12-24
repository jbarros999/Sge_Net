namespace SGe.Net.Domain.Menu;

/// <summary>Item de menu (rotina) — espelha _cad_rotinas: caption (Descricao) + ordem dentro da tela.</summary>
public sealed record ItemRotinaMenu(int IdRotina, string Descricao, int Ordem);

/// <summary>
/// Grupo de menu — espelha _cad_telas (a "tela" pai) + suas rotinas (filhas).
/// Estrutura e captions vêm do banco (menu dirigido por dados, desenho do SGe).
/// </summary>
public sealed record GrupoMenu(string Chave, string Descricao, int Ordem, IReadOnlyList<ItemRotinaMenu> Rotinas);

/// <summary>Porta (Domain) para a estrutura de menu (telas/grupos + rotinas). Acessos filtram depois.</summary>
public interface IMenuRepository
{
    /// <summary>Árvore de menu: grupos (_cad_telas) ordenados, cada um com suas rotinas (_cad_rotinas).</summary>
    Task<IReadOnlyList<GrupoMenu>> GruposAsync(CancellationToken ct = default);
}
