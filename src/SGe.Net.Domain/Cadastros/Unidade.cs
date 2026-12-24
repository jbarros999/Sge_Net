using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Cadastros;

/// <summary>
/// Unidade de medida (cad_unidades). Init props (não posicional) para o Dapper coagir
/// tinyint/smallint → int no setter (record posicional quebra a materialização).
/// <see cref="Riscado"/>/<see cref="Cor"/> vêm do join com cad_status só na listagem
/// (padrão do SGe: a grade pinta a linha conforme o status; inativo = riscado).
/// </summary>
public sealed record Unidade
{
    public int Id { get; init; }
    public int IdStatus { get; init; }
    public string Codigo { get; init; } = "";
    public string Descricao { get; init; } = "";
    public string Sigla { get; init; } = "";
    public string StatusDescricao { get; init; } = "";

    // Formatação dirigida pelo status (somente exibição na lista).
    public bool Riscado { get; init; }
    public string Cor { get; init; } = "";
}

public interface IUnidadeRepository
{
    Task<PagedResult<Unidade>> ListarAsync(CadastroFiltro filtro, CancellationToken ct = default);
    Task<Unidade?> ObterPorIdAsync(int id, CancellationToken ct = default);
    Task<int> CriarAsync(Unidade item, CancellationToken ct = default);
    Task<bool> AtualizarAsync(int id, Unidade item, CancellationToken ct = default);
    /// <summary>Já existe unidade com esta sigla? (idempotência — exclui o próprio id na edição).</summary>
    Task<bool> SiglaExisteAsync(string sigla, int idExcluir, CancellationToken ct = default);
}
