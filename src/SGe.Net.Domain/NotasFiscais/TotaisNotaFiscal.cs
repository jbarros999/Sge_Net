namespace SGe.Net.Domain.NotasFiscais;

/// <summary>Totais fiscais consolidados da nota (resultado de <see cref="NotaFiscal.CalcularTotais"/>).</summary>
public sealed record TotaisNotaFiscal
{
    public decimal TotalProdutos { get; init; }
    public decimal BaseIcms { get; init; }
    public decimal ValorIcms { get; init; }
    public decimal BaseIcmsSt { get; init; }
    public decimal ValorIcmsSt { get; init; }
    public decimal BaseIpi { get; init; }
    public decimal ValorIpi { get; init; }
    public decimal IcmsIsento { get; init; }
    public decimal IcmsOutros { get; init; }
    public decimal InssValor { get; init; }
    public decimal BasePis { get; init; }
    public decimal ValorPis { get; init; }
    public decimal BaseCofins { get; init; }
    public decimal ValorCofins { get; init; }
    public decimal TotalNota { get; init; }
}
