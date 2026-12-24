using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Common;
using SGe.Net.Application.Producao;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Producao;

namespace SGe.Net.Api.Controllers;

/// <summary>Cadastro de Composição (BOM/receita do produto acabado). Rotina 123.</summary>
[ApiController]
[Route("api/composicoes")]
[ExigeRotina(123)]
public sealed class ComposicoesController(ComposicaoService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<ComposicaoListItemDto>>> Listar(
        [FromQuery] string? termo,
        [FromQuery] string ordenarPor = "produto",
        [FromQuery] bool descendente = false,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 50,
        CancellationToken ct = default)
    {
        var filtro = new ComposicaoFiltro(termo, ordenarPor, descendente, pagina, tamanho);
        return Ok(await service.ListarAsync(filtro, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ComposicaoDetalheDto>> Obter(int id, CancellationToken ct = default)
    {
        ComposicaoDetalheDto? c = await service.ObterAsync(id, ct);
        return c is null ? NotFound() : Ok(c);
    }

    [HttpPost]
    public async Task<ActionResult<ComposicaoDetalheDto>> Criar([FromBody] ComposicaoInputDto dto, CancellationToken ct = default)
    {
        ComposicaoDetalheDto criado = await service.CriarAsync(dto, ct);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ComposicaoDetalheDto>> Atualizar(int id, [FromBody] ComposicaoInputDto dto, CancellationToken ct = default)
    {
        ComposicaoDetalheDto? atualizado = await service.AtualizarAsync(id, dto, ct);
        return atualizado is null ? NotFound() : Ok(atualizado);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir(int id, CancellationToken ct = default)
    {
        bool ok = await service.ExcluirAsync(id, ct);
        return ok ? NoContent() : NotFound();
    }
}
