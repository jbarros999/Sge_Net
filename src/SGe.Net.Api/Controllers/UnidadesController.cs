using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Domain.Cadastros;
using SGe.Net.Domain.Common;

namespace SGe.Net.Api.Controllers;

/// <summary>Cadastro auxiliar: Unidades de medida (cad_unidades).</summary>
[ApiController]
[Route("api/unidades")]
[ExigeRotina(16)]
public sealed class UnidadesController(IUnidadeRepository repo) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<Unidade>>> Listar(
        [FromQuery] string? termo, [FromQuery] string ordenarPor = "descricao",
        [FromQuery] bool descendente = false, [FromQuery] int pagina = 1, [FromQuery] int tamanho = 50,
        CancellationToken ct = default) =>
        Ok(await repo.ListarAsync(new CadastroFiltro(termo, ordenarPor, descendente, pagina, tamanho), ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Unidade>> Obter(int id, CancellationToken ct = default)
    {
        var item = await repo.ObterPorIdAsync(id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<Unidade>> Criar([FromBody] Unidade item, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(item.Descricao) || string.IsNullOrWhiteSpace(item.Sigla))
            return BadRequest(new { erros = new[] { "Descrição e sigla são obrigatórias." } });
        if (await repo.SiglaExisteAsync(item.Sigla, 0, ct))
            return Conflict(new { erros = new[] { $"Já existe uma unidade com a sigla '{item.Sigla.Trim()}'." } });
        int id = await repo.CriarAsync(item, ct);
        return CreatedAtAction(nameof(Obter), new { id }, await repo.ObterPorIdAsync(id, ct));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<Unidade>> Atualizar(int id, [FromBody] Unidade item, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(item.Descricao) || string.IsNullOrWhiteSpace(item.Sigla))
            return BadRequest(new { erros = new[] { "Descrição e sigla são obrigatórias." } });
        if (await repo.SiglaExisteAsync(item.Sigla, id, ct))
            return Conflict(new { erros = new[] { $"Já existe uma unidade com a sigla '{item.Sigla.Trim()}'." } });
        bool ok = await repo.AtualizarAsync(id, item, ct);
        return ok ? Ok(await repo.ObterPorIdAsync(id, ct)) : NotFound();
    }
}
