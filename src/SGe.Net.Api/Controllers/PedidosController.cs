using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Common;
using SGe.Net.Application.Pedidos;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Pedidos;

namespace SGe.Net.Api.Controllers;

/// <summary>Pedidos de Saída (rotina 17) e Entrada (rotina 53). Cálculo fiscal no servidor.</summary>
[ApiController]
[Route("api/pedidos")]
[ExigeRotina(17, 53)]
public sealed class PedidosController(PedidoService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<PedidoListItemDto>>> Listar(
        [FromQuery] string tipo = "saida",
        [FromQuery] string? termo = null,
        [FromQuery] string ordenarPor = "data",
        [FromQuery] bool descendente = true,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 50,
        [FromQuery] Dictionary<string, string>? filtros = null,
        CancellationToken ct = default)
    {
        var t = string.Equals(tipo, "entrada", StringComparison.OrdinalIgnoreCase) ? TipoPedido.Entrada : TipoPedido.Saida;
        return Ok(await service.ListarAsync(new PedidoFiltro(t, termo, ordenarPor, descendente, pagina, tamanho, filtros), ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PedidoDto>> Obter(int id, CancellationToken ct = default)
    {
        PedidoDto? p = await service.ObterAsync(id, ct);
        return p is null ? NotFound() : Ok(p);
    }

    /// <summary>Calcula o pedido (fiscal + totais) sem gravar — preview ao vivo.</summary>
    [HttpPost("calcular")]
    public async Task<ActionResult<PedidoDto>> Calcular([FromBody] PedidoInputDto dto, CancellationToken ct = default) =>
        Ok(await service.CalcularAsync(dto, ct));

    [HttpPost]
    public async Task<ActionResult<PedidoDto>> Criar([FromBody] PedidoInputDto dto, CancellationToken ct = default)
    {
        PedidoDto criado = await service.CriarAsync(dto, ct);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<PedidoDto>> Atualizar(int id, [FromBody] PedidoInputDto dto, CancellationToken ct = default)
    {
        PedidoDto? atualizado = await service.AtualizarAsync(id, dto, ct);
        return atualizado is null ? NotFound() : Ok(atualizado);
    }

    /// <summary>Confirma o pedido e gera a conta a receber/pagar (dirigido pela natureza).</summary>
    [HttpPost("{id:int}/confirmar")]
    public async Task<ActionResult<PedidoDto>> Confirmar(int id, CancellationToken ct = default)
    {
        PedidoDto? p = await service.ConfirmarAsync(id, ct);
        return p is null ? NotFound() : Ok(p);
    }

    /// <summary>Confirma vários pedidos marcados na lista (gera nota/estoque/financeiro de cada um).
    /// Retorna um resultado por pedido — falhas não abortam os demais.</summary>
    [HttpPost("confirmar-lote")]
    public async Task<ActionResult<IReadOnlyList<ResultadoLoteDto>>> ConfirmarLote([FromBody] ConfirmarLoteRequest req, CancellationToken ct = default)
    {
        if (req.Ids is null || req.Ids.Count == 0)
            return BadRequest(new { erros = new[] { "Selecione ao menos um pedido para confirmar." } });
        return Ok(await service.ConfirmarLoteAsync(req.Ids, ct));
    }

    /// <summary>Reabre o pedido Confirmado (→ Aberto), com estorno completo dos efeitos do Confirmar.</summary>
    [HttpPost("{id:int}/reabrir")]
    public async Task<ActionResult<PedidoDto>> Reabrir(int id, CancellationToken ct = default)
    {
        PedidoDto? p = await service.ReabrirAsync(id, ct);
        return p is null ? NotFound() : Ok(p);
    }

    /// <summary>Cancela o pedido (idStatus = cancelado da rotina).</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancelar(int id, CancellationToken ct = default)
    {
        bool ok = await service.CancelarAsync(id, ct);
        return ok ? NoContent() : NotFound();
    }
}
