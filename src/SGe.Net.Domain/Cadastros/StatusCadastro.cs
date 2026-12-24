using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Cadastros;

/// <summary>
/// Status (cad_status) — multi-rotina (idRotina → _cad_rotinas). Cada linha carrega a própria
/// formatação (Cor/Bold/Italic/Strike/UnderLine) que a grade aplica (padrão do SGe).
/// <see cref="Cor"/> é o valor cru do legado (VB6) na edição; na lista vem convertido p/ CSS.
/// </summary>
public sealed record StatusCadastro
{
    public int Id { get; init; }
    public int IdRotina { get; init; }
    public string Codigo { get; init; } = "";
    public string Descricao { get; init; } = "";
    public string Cor { get; init; } = "";
    public bool Bold { get; init; }
    public bool Italic { get; init; }
    public bool Strike { get; init; }
    public bool Underline { get; init; }
    public string FontName { get; init; } = "";
    public decimal Size { get; init; }
    public decimal Weight { get; init; }

    // Exibição na lista.
    public string RotinaNome { get; init; } = "";
    public bool Riscado { get; init; }
}

public interface IStatusCadastroRepository
{
    Task<PagedResult<StatusCadastro>> ListarAsync(CadastroFiltro filtro, CancellationToken ct = default);
    Task<StatusCadastro?> ObterPorIdAsync(int id, CancellationToken ct = default);
    Task<int> CriarAsync(StatusCadastro item, CancellationToken ct = default);
    Task<bool> AtualizarAsync(int id, StatusCadastro item, CancellationToken ct = default);
    Task<bool> DescricaoExisteAsync(string descricao, int idRotina, int idExcluir, CancellationToken ct = default);
}
