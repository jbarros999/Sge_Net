using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Domain.Cadastros;
using SGe.Net.Domain.Common;

namespace SGe.Net.Api.Controllers;

/// <summary>Cadastro auxiliar: CSOSN (Simples Nacional) — tab_csosn.</summary>
[ApiController]
[Route("api/csosn")]
public sealed class CsosnController(ICsosnRepository repo) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<Csosn>>> Listar(
        [FromQuery] string? termo, [FromQuery] string ordenarPor = "descricao",
        [FromQuery] bool descendente = false, [FromQuery] int pagina = 1, [FromQuery] int tamanho = 50,
        CancellationToken ct = default) =>
        Ok(await repo.ListarAsync(new CadastroFiltro(termo, ordenarPor, descendente, pagina, tamanho), ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Csosn>> Obter(int id, CancellationToken ct = default)
    {
        var item = await repo.ObterPorIdAsync(id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    [ExigeAdmin]
    public async Task<ActionResult<Csosn>> Criar([FromBody] Csosn item, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(item.Descricao))
            return BadRequest(new { erros = new[] { "A descrição é obrigatória." } });
        if (await repo.CodigoExisteAsync(item.Codigo, 0, ct))
            return Conflict(new { erros = new[] { $"Já existe um CSOSN com o código {item.Codigo}." } });
        int id = await repo.CriarAsync(item, ct);
        return CreatedAtAction(nameof(Obter), new { id }, await repo.ObterPorIdAsync(id, ct));
    }

    [HttpPut("{id:int}")]
    [ExigeAdmin]
    public async Task<ActionResult<Csosn>> Atualizar(int id, [FromBody] Csosn item, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(item.Descricao))
            return BadRequest(new { erros = new[] { "A descrição é obrigatória." } });
        if (await repo.CodigoExisteAsync(item.Codigo, id, ct))
            return Conflict(new { erros = new[] { $"Já existe um CSOSN com o código {item.Codigo}." } });
        bool ok = await repo.AtualizarAsync(id, item, ct);
        return ok ? Ok(await repo.ObterPorIdAsync(id, ct)) : NotFound();
    }

    /// <summary>Inativa (soft-delete: Ativo='N').</summary>
    [HttpDelete("{id:int}")]
    [ExigeAdmin]
    public async Task<IActionResult> Inativar(int id, CancellationToken ct = default) =>
        await repo.InativarAsync(id, ct) ? NoContent() : NotFound();
}
