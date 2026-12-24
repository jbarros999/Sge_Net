using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Domain.Cadastros;
using SGe.Net.Domain.Common;

namespace SGe.Net.Api.Controllers;

/// <summary>Cadastro auxiliar: Naturezas de operação (cad_naturezas).</summary>
[ApiController]
[Route("api/naturezas")]
public sealed class NaturezasController(INaturezaRepository repo) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<Natureza>>> Listar(
        [FromQuery] string? termo, [FromQuery] string ordenarPor = "nome",
        [FromQuery] bool descendente = false, [FromQuery] int pagina = 1, [FromQuery] int tamanho = 50,
        CancellationToken ct = default) =>
        Ok(await repo.ListarAsync(new CadastroFiltro(termo, ordenarPor, descendente, pagina, tamanho), ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Natureza>> Obter(int id, CancellationToken ct = default)
    {
        var item = await repo.ObterPorIdAsync(id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    [ExigeAdmin]
    public async Task<ActionResult<Natureza>> Criar([FromBody] Natureza item, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(item.Nome))
            return BadRequest(new { erros = new[] { "A natureza (nome) é obrigatória." } });
        if (await repo.ExisteAsync(item.Cfop, item.Nome, 0, ct))
            return Conflict(new { erros = new[] { "Já existe uma natureza com este CFOP e nome." } });
        int id = await repo.CriarAsync(item, ct);
        return CreatedAtAction(nameof(Obter), new { id }, await repo.ObterPorIdAsync(id, ct));
    }

    [HttpPut("{id:int}")]
    [ExigeAdmin]
    public async Task<ActionResult<Natureza>> Atualizar(int id, [FromBody] Natureza item, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(item.Nome))
            return BadRequest(new { erros = new[] { "A natureza (nome) é obrigatória." } });
        if (await repo.ExisteAsync(item.Cfop, item.Nome, id, ct))
            return Conflict(new { erros = new[] { "Já existe uma natureza com este CFOP e nome." } });
        bool ok = await repo.AtualizarAsync(id, item, ct);
        return ok ? Ok(await repo.ObterPorIdAsync(id, ct)) : NotFound();
    }

    /// <summary>Inativa (soft-delete: Ativo='N').</summary>
    [HttpDelete("{id:int}")]
    [ExigeAdmin]
    public async Task<IActionResult> Inativar(int id, CancellationToken ct = default) =>
        await repo.InativarAsync(id, ct) ? NoContent() : NotFound();
}
