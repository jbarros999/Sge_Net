using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Comissoes;

namespace SGe.Net.Api.Controllers;

/// <summary>Apuração de Comissões (NOVO — vendas × % do vendedor por período). Rotina 59.</summary>
[ApiController]
[Route("api/comissoes")]
[ExigeRotina(59)]
public sealed class ComissoesController(ComissaoService service) : ControllerBase
{
    [HttpGet("apuracao")]
    public async Task<ActionResult<ApuracaoComissaoResultadoDto>> Apuracao(
        [FromQuery] string dataInicio,
        [FromQuery] string dataFim,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dataInicio) || string.IsNullOrWhiteSpace(dataFim))
            return BadRequest(new { erros = new[] { "Informe o período (dataInicio e dataFim)." } });
        return Ok(await service.ApurarAsync(dataInicio, dataFim, ct));
    }
}
