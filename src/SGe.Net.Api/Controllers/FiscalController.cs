using Microsoft.AspNetCore.Mvc;
using SGe.Net.Application.Fiscal;
using SGe.Net.Domain.Fiscal;

namespace SGe.Net.Api.Controllers;

/// <summary>Apuração fiscal (ICMS/IPI) a partir do livro fiscal. Read-only, autenticado.</summary>
[ApiController]
[Route("api/fiscal")]
public sealed class FiscalController(ApuracaoFiscalService service) : ControllerBase
{
    [HttpGet("apuracao")]
    public async Task<ActionResult<ApuracaoFiscalResultado>> Apuracao(
        [FromQuery] string dataInicio, [FromQuery] string dataFim,
        [FromQuery] decimal outrosDebitos = 0, [FromQuery] decimal estornoCreditos = 0,
        [FromQuery] decimal outrosCreditos = 0, [FromQuery] decimal estornoDebitos = 0,
        [FromQuery] decimal saldoCredorAnterior = 0, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dataInicio) || string.IsNullOrWhiteSpace(dataFim))
            return BadRequest(new { erros = new[] { "Informe o período (data inicial e final)." } });

        var filtro = new ApuracaoFiscalFiltro(dataInicio, dataFim,
            outrosDebitos, estornoCreditos, outrosCreditos, estornoDebitos, saldoCredorAnterior);
        return Ok(await service.ApurarAsync(filtro, ct));
    }
}
