using SGe.Net.Domain.Common;

namespace SGe.Net.Application.Relatorios;

/// <summary>Relatórios analíticos (estoque, produção). Consultas read-only.</summary>
public sealed class RelatorioService(IRelatorioRepository repositorio)
{
    public Task<PagedResult<EstoquePosicaoDto>> EstoquePosicaoAsync(string? termo, int pagina, int tamanho, CancellationToken ct = default) =>
        repositorio.EstoquePosicaoAsync(termo, pagina, tamanho, ct);

    public Task<IReadOnlyList<EstoqueMovimentoDto>> EstoqueMovimentoAsync(int idProduto, string dataInicio, string dataFim, CancellationToken ct = default) =>
        repositorio.EstoqueMovimentoAsync(idProduto, dataInicio, dataFim, ct);

    public Task<IReadOnlyList<BoletimProducaoDto>> BoletimProducaoAsync(string dataInicio, string dataFim, CancellationToken ct = default) =>
        repositorio.BoletimProducaoAsync(dataInicio, dataFim, ct);
}
