using SGe.Net.Domain.Dashboard;

namespace SGe.Net.Application.Dashboard;

/// <summary>Serviço da Área de Trabalho (home). Hoje só projeta o resumo; ponto de extensão p/ regras futuras.</summary>
public sealed class DashboardService(IDashboardRepository repo)
{
    public Task<DashboardResumo> ResumoAsync(DashboardFiltro filtro, CancellationToken ct = default) =>
        repo.ObterResumoAsync(filtro, ct);
}
