using Microsoft.AspNetCore.Mvc;
using SGe.Net.Application.Relatorios;
using SGe.Net.Domain.Common;

namespace SGe.Net.Api.Controllers;

/// <summary>Relatórios analíticos (estoque, produção). Read-only, autenticado.</summary>
[ApiController]
[Route("api/relatorios")]
public sealed class RelatoriosController(RelatorioService service) : ControllerBase
{
    [HttpGet("estoque-posicao")]
    public async Task<ActionResult<PagedResult<EstoquePosicaoDto>>> EstoquePosicao(
        [FromQuery] string? termo, [FromQuery] int pagina = 1, [FromQuery] int tamanho = 50, CancellationToken ct = default) =>
        Ok(await service.EstoquePosicaoAsync(termo, pagina, tamanho, ct));

    [HttpGet("estoque-movimento")]
    public async Task<ActionResult<IReadOnlyList<EstoqueMovimentoDto>>> EstoqueMovimento(
        [FromQuery] int idProduto, [FromQuery] string dataInicio, [FromQuery] string dataFim, CancellationToken ct = default)
    {
        if (idProduto <= 0 || string.IsNullOrWhiteSpace(dataInicio) || string.IsNullOrWhiteSpace(dataFim))
            return BadRequest(new { erros = new[] { "Informe o produto e o período." } });
        return Ok(await service.EstoqueMovimentoAsync(idProduto, dataInicio, dataFim, ct));
    }

    [HttpGet("boletim-producao")]
    public async Task<ActionResult<IReadOnlyList<BoletimProducaoDto>>> BoletimProducao(
        [FromQuery] string dataInicio, [FromQuery] string dataFim, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dataInicio) || string.IsNullOrWhiteSpace(dataFim))
            return BadRequest(new { erros = new[] { "Informe o período." } });
        return Ok(await service.BoletimProducaoAsync(dataInicio, dataFim, ct));
    }
}
