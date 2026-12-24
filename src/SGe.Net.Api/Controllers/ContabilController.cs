using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Common;
using SGe.Net.Application.Contabil;
using SGe.Net.Domain.Contabil;

namespace SGe.Net.Api.Controllers;

/// <summary>Contabilidade — razonete/razão de uma conta. Autenticado (fallback policy).</summary>
[ApiController]
[Route("api/contabil")]
[ExigeAdmin]
public sealed class ContabilController(ContabilService service) : ControllerBase
{
    /// <summary>Razonete da conta no período: lançamentos (débito/crédito) + saldo corrente + totais.</summary>
    [HttpGet("razonete")]
    public async Task<ActionResult<Razonete>> Razonete(
        [FromQuery] int idConta, [FromQuery] long dataInicio, [FromQuery] long dataFim, CancellationToken ct = default)
    {
        return Ok(await service.RazoneteAsync(idConta, dataInicio, dataFim, ct));
    }

    /// <summary>Lista lançamentos contábeis (arq_lancto) no período, opcionalmente de uma conta.</summary>
    [HttpGet("lancamentos")]
    public async Task<ActionResult<IReadOnlyList<LanctoContabil>>> ListarLancamentos(
        [FromQuery] long dataInicio, [FromQuery] long dataFim, [FromQuery] int idConta = 0, CancellationToken ct = default)
    {
        return Ok(await service.ListarLanctosAsync(dataInicio, dataFim, idConta, ct));
    }

    /// <summary>Cria um lançamento manual (1 débito × 1 crédito).</summary>
    [HttpPost("lancamentos")]
    public async Task<IActionResult> CriarLancamento([FromBody] LanctoInput dto, CancellationToken ct = default)
    {
        int id = await service.CriarLanctoAsync(dto, ct);
        return CreatedAtAction(nameof(ListarLancamentos), new { }, new { id });
    }

    /// <summary>Exclui (estorna) um lançamento.</summary>
    [HttpDelete("lancamentos/{id:int}")]
    public async Task<IActionResult> ExcluirLancamento(int id, CancellationToken ct = default) =>
        await service.ExcluirLanctoAsync(id, ct) ? NoContent() : NotFound();

    /// <summary>Balancete: todas as contas com débitos/créditos e saldo no período.</summary>
    [HttpGet("balancete")]
    public async Task<ActionResult<IReadOnlyList<BalanceteLinha>>> Balancete(
        [FromQuery] long dataInicio, [FromQuery] long dataFim, CancellationToken ct = default)
    {
        return Ok(await service.BalanceteAsync(dataInicio, dataFim, ct));
    }

    /// <summary>Plano de contas hierárquico (árvore por prefixo do Código) com saldo consolidado.</summary>
    [HttpGet("plano-hierarquico")]
    public async Task<ActionResult<IReadOnlyList<PlanoContaNo>>> PlanoHierarquico(
        [FromQuery] long dataAte = 0, CancellationToken ct = default) =>
        Ok(await service.PlanoHierarquicoAsync(dataAte, ct));
}
