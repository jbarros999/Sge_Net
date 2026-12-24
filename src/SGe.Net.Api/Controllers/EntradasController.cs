using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Common;
using SGe.Net.Application.Entradas;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Entradas;

namespace SGe.Net.Api.Controllers;

/// <summary>NF de Fornecedor (entrada de compra — arq_entradas). Confirmar dá entrada no estoque. Rotina 132.</summary>
[ApiController]
[Route("api/entradas")]
[ExigeRotina(132)]
public sealed class EntradasController(EntradaService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<EntradaListItem>>> Listar(
        [FromQuery] string? termo,
        [FromQuery] string ordenarPor = "data",
        [FromQuery] bool descendente = true,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 50,
        CancellationToken ct = default)
    {
        var filtro = new EntradaFiltro(termo, ordenarPor, descendente, pagina, tamanho);
        return Ok(await service.ListarAsync(filtro, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EntradaDetalhe>> Obter(int id, CancellationToken ct = default)
    {
        EntradaDetalhe? e = await service.ObterAsync(id, ct);
        return e is null ? NotFound() : Ok(e);
    }

    [HttpPost]
    public async Task<ActionResult<EntradaDetalhe>> Criar([FromBody] EntradaGravacao dto, CancellationToken ct = default)
    {
        EntradaDetalhe criado = await service.CriarAsync(dto, ct);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<EntradaDetalhe>> Atualizar(int id, [FromBody] EntradaGravacao dto, CancellationToken ct = default)
    {
        EntradaDetalhe? atualizado = await service.AtualizarAsync(id, dto, ct);
        return atualizado is null ? NotFound() : Ok(atualizado);
    }

    [HttpPost("{id:int}/confirmar")]
    public async Task<ActionResult<EntradaDetalhe>> Confirmar(int id, CancellationToken ct = default)
    {
        EntradaDetalhe? e = await service.ConfirmarAsync(id, ct);
        return e is null ? NotFound() : Ok(e);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancelar(int id, CancellationToken ct = default)
    {
        bool ok = await service.CancelarAsync(id, ct);
        return ok ? NoContent() : NotFound();
    }
}
