using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Cadastros;

/// <summary>
/// Categoria (cad_categorias) — cadastro multi-rotina (idRotina → _cad_rotinas).
/// Versão plana nesta fase (hierarquia idPai/idRoot fica para depois).
/// </summary>
public sealed record Categoria
{
    public int Id { get; init; }
    public int IdRotina { get; init; }
    public int IdStatus { get; init; }
    public string Codigo { get; init; } = "";
    public string Descricao { get; init; } = "";
    public string Observacao { get; init; } = "";

    // Exibição na lista.
    public string RotinaNome { get; init; } = "";
    public string StatusDescricao { get; init; } = "";
    public bool Riscado { get; init; }
    public string Cor { get; init; } = "";
}

public interface ICategoriaRepository
{
    Task<PagedResult<Categoria>> ListarAsync(CadastroFiltro filtro, CancellationToken ct = default);
    Task<Categoria?> ObterPorIdAsync(int id, CancellationToken ct = default);
    Task<int> CriarAsync(Categoria item, CancellationToken ct = default);
    Task<bool> AtualizarAsync(int id, Categoria item, CancellationToken ct = default);
    /// <summary>Duplicidade: mesma descrição na mesma rotina.</summary>
    Task<bool> DescricaoExisteAsync(string descricao, int idRotina, int idExcluir, CancellationToken ct = default);
}
