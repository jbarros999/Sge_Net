using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Common;
using SGe.Net.Application.Correntistas;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Correntistas;

namespace SGe.Net.Api.Controllers;

/// <summary>Cadastro de Correntista (identidade unificada) + endereços/contatos. Rotina 98.</summary>
[ApiController]
[Route("api/correntistas")]
[ExigeRotina(98)]
public sealed class CorrentistasController(CorrentistaService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<CorrentistaListItemDto>>> Listar(
        [FromQuery] string? termo,
        [FromQuery] string ordenarPor = "razaoSocial",
        [FromQuery] bool descendente = false,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 50,
        CancellationToken ct = default)
    {
        var filtro = new CorrentistaFiltro(termo, ordenarPor, descendente, pagina, tamanho);
        return Ok(await service.ListarAsync(filtro, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CorrentistaDetalheDto>> Obter(int id, CancellationToken ct = default)
    {
        CorrentistaDetalheDto? c = await service.ObterAsync(id, ct);
        return c is null ? NotFound() : Ok(c);
    }

    [HttpPost]
    public async Task<ActionResult<CorrentistaDetalheDto>> Criar([FromBody] CorrentistaInputDto dto, CancellationToken ct = default)
    {
        CorrentistaDetalheDto criado = await service.CriarAsync(dto, ct);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CorrentistaDetalheDto>> Atualizar(int id, [FromBody] CorrentistaInputDto dto, CancellationToken ct = default)
    {
        CorrentistaDetalheDto? atualizado = await service.AtualizarAsync(id, dto, ct);
        return atualizado is null ? NotFound() : Ok(atualizado);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Inativar(int id, CancellationToken ct = default)
    {
        bool ok = await service.InativarAsync(id, ct);
        return ok ? NoContent() : NotFound();
    }
}
