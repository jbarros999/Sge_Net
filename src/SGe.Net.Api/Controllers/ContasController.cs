using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Common;
using SGe.Net.Application.Financeiro;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Financeiro;

namespace SGe.Net.Api.Controllers;

/// <summary>Contas a Receber (rotina 19) e a Pagar (rotina 18). Genérico por ?tipo=receber|pagar.</summary>
[ApiController]
[Route("api/contas")]
[ExigeRotina(19, 18)]
public sealed class ContasController(ContaService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<ContaListItemDto>>> Listar(
        [FromQuery] string tipo = "receber",
        [FromQuery] string? termo = null,
        [FromQuery] string ordenarPor = "vencimento",
        [FromQuery] bool descendente = true,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 50,
        [FromQuery] Dictionary<string, string>? filtros = null,
        CancellationToken ct = default)
    {
        var t = ContaService.ParseTipo(tipo);
        return Ok(await service.ListarAsync(new ContaFiltro(t, termo, ordenarPor, descendente, pagina, tamanho, filtros), ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ContaDto>> Obter(int id, [FromQuery] string tipo = "receber", CancellationToken ct = default)
    {
        ContaDto? c = await service.ObterAsync(ContaService.ParseTipo(tipo), id, ct);
        return c is null ? NotFound() : Ok(c);
    }

    /// <summary>Cria um título avulso (sem pedido). Correntista vai em idDebito (fiel ao legado).</summary>
    [HttpPost]
    public async Task<IActionResult> CriarAvulso([FromQuery] string tipo, [FromBody] ContaAvulsaInputDto dto, CancellationToken ct = default)
    {
        int id = await service.CriarAvulsoAsync(ContaService.ParseTipo(tipo), dto, ct);
        return CreatedAtAction(nameof(Obter), new { id, tipo }, new { id });
    }

    /// <summary>Baixa (paga) uma parcela do título.</summary>
    [HttpPost("parcelas/{idParcela:int}/baixar")]
    public async Task<IActionResult> Baixar(int idParcela, [FromQuery] string tipo, [FromBody] BaixaInputDto dto, CancellationToken ct = default)
    {
        bool ok = await service.BaixarAsync(ContaService.ParseTipo(tipo), idParcela, dto, ct);
        return ok ? NoContent() : NotFound();
    }

    /// <summary>Estorna uma baixa (apaga a baixa + seus lançamentos contábeis e recalcula a parcela/título).</summary>
    [HttpDelete("baixas/{idBaixa:int}")]
    public async Task<IActionResult> EstornarBaixa(int idBaixa, [FromQuery] string tipo, CancellationToken ct = default)
    {
        bool ok = await service.EstornarBaixaAsync(ContaService.ParseTipo(tipo), idBaixa, ct);
        return ok ? NoContent() : NotFound();
    }

    /// <summary>Cancela o título (só se Pendente, sem baixas). Status do cabeçalho + itens → Cancelada.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancelar(int id, [FromQuery] string tipo, CancellationToken ct = default)
    {
        bool ok = await service.CancelarTituloAsync(ContaService.ParseTipo(tipo), id, ct);
        return ok ? NoContent() : NotFound();
    }
}
