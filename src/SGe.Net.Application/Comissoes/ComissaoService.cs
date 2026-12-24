using SGe.Net.Domain.Comissoes;

namespace SGe.Net.Application.Comissoes;

public sealed record ApuracaoComissaoDto(
    int IdVendedor, string Vendedor, int QtdPedidos, decimal TotalVendas, decimal Percentual, decimal Comissao);

public sealed record ApuracaoComissaoResultadoDto(
    IReadOnlyList<ApuracaoComissaoDto> Linhas, decimal TotalVendas, decimal TotalComissao);

/// <summary>Apuração de comissões (NOVO — não existe no legado): vendas × % efetivo do vendedor, por período.</summary>
public sealed class ComissaoService(IComissaoApuracaoRepository repositorio)
{
    public async Task<ApuracaoComissaoResultadoDto> ApurarAsync(string dataInicio, string dataFim, CancellationToken ct = default)
    {
        IReadOnlyList<ApuracaoComissao> linhas = await repositorio.ApurarAsync(new ApuracaoFiltro(dataInicio, dataFim), ct);
        var dtos = linhas
            .Select(l => new ApuracaoComissaoDto(l.IdVendedor, l.Vendedor, l.QtdPedidos, l.TotalVendas, l.Percentual, l.Comissao))
            .ToList();
        return new ApuracaoComissaoResultadoDto(dtos, dtos.Sum(d => d.TotalVendas), dtos.Sum(d => d.Comissao));
    }
}
