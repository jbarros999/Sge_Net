using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Cadastros;

/// <summary>CSOSN — Código de Situação da Operação no Simples Nacional (tab_csosn). Flags S/N → bool.</summary>
public sealed record Csosn
{
    public int Id { get; init; }
    public int IdStatus { get; init; }
    public int Codigo { get; init; }            // coluna CSOSN
    public string Descricao { get; init; } = "";
    public bool Entrada { get; init; }           // 'E' = entrada / 'S' = saída
    public bool Ativo { get; init; }
    public bool Icms { get; init; }
    public bool Isento { get; init; }
    public bool IcmsSubst { get; init; }
    public bool Ipi { get; init; }
    public string StatusDescricao { get; init; } = "";

    // Exibição na lista (riscado = inativo).
    public bool Riscado { get; init; }
    public string Cor { get; init; } = "";
}

public interface ICsosnRepository
{
    Task<PagedResult<Csosn>> ListarAsync(CadastroFiltro filtro, CancellationToken ct = default);
    Task<Csosn?> ObterPorIdAsync(int id, CancellationToken ct = default);
    Task<int> CriarAsync(Csosn item, CancellationToken ct = default);
    Task<bool> AtualizarAsync(int id, Csosn item, CancellationToken ct = default);
    Task<bool> CodigoExisteAsync(int codigo, int idExcluir, CancellationToken ct = default);
    /// <summary>Inativa (soft-delete): Ativo = 'N'.</summary>
    Task<bool> InativarAsync(int id, CancellationToken ct = default);
}
