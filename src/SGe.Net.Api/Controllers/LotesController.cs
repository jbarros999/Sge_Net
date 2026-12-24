using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Common;
using SGe.Net.Application.Producao;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Producao;

namespace SGe.Net.Api.Controllers;

/// <summary>Recebimento de Lote (entrada de matéria-prima dos produtores). Rotina 125.</summary>
[ApiController]
[Route("api/lotes")]
[ExigeRotina(125)]
public sealed class LotesController(LoteService service) : ControllerBase
{
    /// <summary>Mestre: resumo agrupado por número de lote.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<LoteResumoItemDto>>> ListarResumo(
        [FromQuery] string? termo,
        [FromQuery] bool descendente = true,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 50,
        CancellationToken ct = default)
    {
        var filtro = new LoteFiltro(termo, "numero", descendente, pagina, tamanho);
        return Ok(await service.ListarResumoAsync(filtro, ct));
    }

    /// <summary>Detalhe: entregas (registros arq_loterecto) de um número de lote.</summary>
    [HttpGet("numero/{numero:int}")]
    public async Task<ActionResult<PagedResult<LoteListItemDto>>> ListarEntregas(
        int numero,
        [FromQuery] string ordenarPor = "data",
        [FromQuery] bool descendente = false,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 200,
        CancellationToken ct = default)
    {
        var filtro = new LoteFiltro(null, ordenarPor, descendente, pagina, tamanho, numero);
        return Ok(await service.ListarAsync(filtro, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LoteDetalheDto>> Obter(int id, CancellationToken ct = default)
    {
        LoteDetalheDto? l = await service.ObterAsync(id, ct);
        return l is null ? NotFound() : Ok(l);
    }

    [HttpPost]
    public async Task<ActionResult<LoteDetalheDto>> Criar([FromBody] LoteInputDto dto, CancellationToken ct = default)
    {
        LoteDetalheDto criado = await service.CriarAsync(dto, ct);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<LoteDetalheDto>> Atualizar(int id, [FromBody] LoteInputDto dto, CancellationToken ct = default)
    {
        LoteDetalheDto? atualizado = await service.AtualizarAsync(id, dto, ct);
        return atualizado is null ? NotFound() : Ok(atualizado);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancelar(int id, CancellationToken ct = default)
    {
        bool ok = await service.CancelarAsync(id, ct);
        return ok ? NoContent() : NotFound();
    }
}
