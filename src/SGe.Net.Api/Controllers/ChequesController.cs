using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Cheques;
using SGe.Net.Application.Common;
using SGe.Net.Domain.Cheques;
using SGe.Net.Domain.Common;

namespace SGe.Net.Api.Controllers;

/// <summary>Controle de Cheques (arq_cheques — lifecycle por status). Rotina 75.</summary>
[ApiController]
[Route("api/cheques")]
[ExigeRotina(75)]
public sealed class ChequesController(ChequeService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<ChequeListItem>>> Listar(
        [FromQuery] string? termo,
        [FromQuery] int? idStatus,
        [FromQuery] string ordenarPor = "vencimento",
        [FromQuery] bool descendente = true,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 50,
        CancellationToken ct = default)
    {
        var filtro = new ChequeFiltro(termo, idStatus, ordenarPor, descendente, pagina, tamanho);
        return Ok(await service.ListarAsync(filtro, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ChequeDetalhe>> Obter(int id, CancellationToken ct = default)
    {
        ChequeDetalhe? c = await service.ObterAsync(id, ct);
        return c is null ? NotFound() : Ok(c);
    }

    [HttpPost("liquidar-lote")]
    public async Task<IActionResult> LiquidarLote([FromBody] LiquidarLoteRequest req, CancellationToken ct = default)
    {
        await service.LiquidarLoteAsync(req.Ids, req.DataCompensacao, ct);
        return NoContent();
    }

    [HttpPost]
    public async Task<ActionResult<ChequeDetalhe>> Criar([FromBody] ChequeDetalhe dto, CancellationToken ct = default)
    {
        ChequeDetalhe criado = await service.CriarAsync(dto, ct);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ChequeDetalhe>> Atualizar(int id, [FromBody] ChequeDetalhe dto, CancellationToken ct = default)
    {
        ChequeDetalhe? atualizado = await service.AtualizarAsync(id, dto, ct);
        return atualizado is null ? NotFound() : Ok(atualizado);
    }

    public sealed record LiquidarLoteRequest(IReadOnlyList<int>? Ids, long DataCompensacao);
}
