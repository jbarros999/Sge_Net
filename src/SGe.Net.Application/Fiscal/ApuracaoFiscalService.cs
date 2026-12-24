using SGe.Net.Domain.Fiscal;

namespace SGe.Net.Application.Fiscal;

/// <summary>
/// Apuração fiscal de ICMS/IPI por período: busca os agregados do livro fiscal (Infra) e aplica o
/// cálculo puro do Domain (subtotais débito/crédito, saldo devedor/credor, imposto a recolher).
/// </summary>
public sealed class ApuracaoFiscalService(IApuracaoFiscalRepository repositorio)
{
    public async Task<ApuracaoFiscalResultado> ApurarAsync(ApuracaoFiscalFiltro filtro, CancellationToken ct = default)
    {
        var agregados = await repositorio.BuscarAgregadosPorCfopAsync(filtro, ct);
        return ApuracaoFiscalCalculo.Montar(agregados, filtro);
    }
}
