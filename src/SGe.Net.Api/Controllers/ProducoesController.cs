using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Common;
using SGe.Net.Application.Producao;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Producao;

namespace SGe.Net.Api.Controllers;

/// <summary>Baixa de Produção (consome lotes de MP pela composição → gera o produto acabado). Rotina 124.</summary>
[ApiController]
[Route("api/producoes")]
[ExigeRotina(124)]
public sealed class ProducoesController(ProducaoService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<ProducaoListItemDto>>> Listar(
        [FromQuery] string? termo,
        [FromQuery] string ordenarPor = "data",
        [FromQuery] bool descendente = true,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 50,
        CancellationToken ct = default)
    {
        var filtro = new ProducaoFiltro(termo, ordenarPor, descendente, pagina, tamanho);
        return Ok(await service.ListarAsync(filtro, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProducaoDetalheDto>> Obter(int id, CancellationToken ct = default)
    {
        ProducaoDetalheDto? o = await service.ObterAsync(id, ct);
        return o is null ? NotFound() : Ok(o);
    }

    /// <summary>Lotes candidatos ao consumo p/ produzir um produto acabado (composição × MP × lotes abertos).</summary>
    [HttpGet("lotes-candidatos/{idProduto:int}")]
    public async Task<ActionResult<IReadOnlyList<LoteCandidatoDto>>> LotesCandidatos(int idProduto, CancellationToken ct = default) =>
        Ok(await service.LotesCandidatosAsync(idProduto, ct));

    [HttpPost]
    public async Task<ActionResult<ProducaoDetalheDto>> Baixar([FromBody] ProducaoInputDto dto, CancellationToken ct = default)
    {
        ProducaoDetalheDto criado = await service.BaixarAsync(dto, ct);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    /// <summary>Cancela a O.P. (status 222) e estorna o consumo dos lotes + o estoque do produto acabado.</summary>
    [HttpPost("{id:int}/cancelar")]
    public async Task<IActionResult> Cancelar(int id, CancellationToken ct = default)
    {
        bool ok = await service.CancelarAsync(id, ct);
        return ok ? NoContent() : NotFound();
    }
}
