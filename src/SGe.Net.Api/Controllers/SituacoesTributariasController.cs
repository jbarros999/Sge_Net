using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Domain.Cadastros;
using SGe.Net.Domain.Common;

namespace SGe.Net.Api.Controllers;

/// <summary>Cadastro auxiliar: Situação Tributária ICMS (tab_sittrib) — pilar do motor fiscal.</summary>
[ApiController]
[Route("api/situacoes-tributarias")]
[ExigeRotina(90)]
public sealed class SituacoesTributariasController(ISituacaoTributariaRepository repo) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<SituacaoTributaria>>> Listar(
        [FromQuery] string? termo, [FromQuery] string ordenarPor = "codigo",
        [FromQuery] bool descendente = false, [FromQuery] int pagina = 1, [FromQuery] int tamanho = 50,
        CancellationToken ct = default) =>
        Ok(await repo.ListarAsync(new CadastroFiltro(termo, ordenarPor, descendente, pagina, tamanho), ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SituacaoTributaria>> Obter(int id, CancellationToken ct = default)
    {
        var item = await repo.ObterPorIdAsync(id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<SituacaoTributaria>> Criar([FromBody] SituacaoTributaria item, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(item.Codigo))
            return BadRequest(new { erros = new[] { "O código (CST) é obrigatório." } });
        if (await repo.CodigoExisteAsync(item.Codigo, 0, ct))
            return Conflict(new { erros = new[] { $"Já existe uma situação tributária com o código '{item.Codigo.Trim()}'." } });
        int id = await repo.CriarAsync(item, ct);
        return CreatedAtAction(nameof(Obter), new { id }, await repo.ObterPorIdAsync(id, ct));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<SituacaoTributaria>> Atualizar(int id, [FromBody] SituacaoTributaria item, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(item.Codigo))
            return BadRequest(new { erros = new[] { "O código (CST) é obrigatório." } });
        if (await repo.CodigoExisteAsync(item.Codigo, id, ct))
            return Conflict(new { erros = new[] { $"Já existe uma situação tributária com o código '{item.Codigo.Trim()}'." } });
        bool ok = await repo.AtualizarAsync(id, item, ct);
        return ok ? Ok(await repo.ObterPorIdAsync(id, ct)) : NotFound();
    }
}
