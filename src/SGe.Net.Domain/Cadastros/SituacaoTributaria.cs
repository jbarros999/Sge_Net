using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Cadastros;

/// <summary>
/// Situação Tributária do ICMS (tab_sittrib) — tabela-pilar do motor fiscal dirigido por dados.
/// As flags Isento/ICMS/ICMSSubst/IPI alimentam o cálculo (IRegrasFiscaisRepository); editá-las
/// aqui ajusta a tributação sem recompilar, como no desenho original.
/// </summary>
public sealed record SituacaoTributaria
{
    public int Id { get; init; }
    public int IdStatus { get; init; }
    public int IdCategoria { get; init; }
    public string Codigo { get; init; } = "";    // CST (ex.: "000", "010")
    public string Descricao { get; init; } = "";
    public bool Isento { get; init; }
    public bool Icms { get; init; }
    public bool IcmsSubst { get; init; }
    public bool Ipi { get; init; }
    public bool ValorIcms { get; init; }
    public string StatusDescricao { get; init; } = "";

    // Exibição na lista (riscado = status inativo).
    public bool Riscado { get; init; }
    public string Cor { get; init; } = "";
}

public interface ISituacaoTributariaRepository
{
    Task<PagedResult<SituacaoTributaria>> ListarAsync(CadastroFiltro filtro, CancellationToken ct = default);
    Task<SituacaoTributaria?> ObterPorIdAsync(int id, CancellationToken ct = default);
    Task<int> CriarAsync(SituacaoTributaria item, CancellationToken ct = default);
    Task<bool> AtualizarAsync(int id, SituacaoTributaria item, CancellationToken ct = default);
    Task<bool> CodigoExisteAsync(string codigo, int idExcluir, CancellationToken ct = default);
}
