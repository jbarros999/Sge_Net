using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Domain.Cadastros;
using SGe.Net.Domain.Common;

namespace SGe.Net.Api.Controllers;

/// <summary>Cadastro auxiliar: Modalidade de determinação da BC do ICMS-ST (tab_modbcst).</summary>
[ApiController]
[Route("api/modalidades-bcst")]
public sealed class ModalidadesBcStController(IModalidadeBcStRepository repo) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<ModalidadeBcSt>>> Listar(
        [FromQuery] string? termo, [FromQuery] string ordenarPor = "descricao",
        [FromQuery] bool descendente = false, [FromQuery] int pagina = 1, [FromQuery] int tamanho = 50,
        CancellationToken ct = default) =>
        Ok(await repo.ListarAsync(new CadastroFiltro(termo, ordenarPor, descendente, pagina, tamanho), ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ModalidadeBcSt>> Obter(int id, CancellationToken ct = default)
    {
        var item = await repo.ObterPorIdAsync(id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    [ExigeAdmin]
    public async Task<ActionResult<ModalidadeBcSt>> Criar([FromBody] ModalidadeBcSt item, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(item.Descricao))
            return BadRequest(new { erros = new[] { "A descrição é obrigatória." } });
        if (await repo.DescricaoExisteAsync(item.Descricao, 0, ct))
            return Conflict(new { erros = new[] { "Já existe uma modalidade com esta descrição." } });
        int id = await repo.CriarAsync(item with { Descricao = item.Descricao.Trim() }, ct);
        return CreatedAtAction(nameof(Obter), new { id }, await repo.ObterPorIdAsync(id, ct));
    }

    [HttpPut("{id:int}")]
    [ExigeAdmin]
    public async Task<ActionResult<ModalidadeBcSt>> Atualizar(int id, [FromBody] ModalidadeBcSt item, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(item.Descricao))
            return BadRequest(new { erros = new[] { "A descrição é obrigatória." } });
        if (await repo.DescricaoExisteAsync(item.Descricao, id, ct))
            return Conflict(new { erros = new[] { "Já existe uma modalidade com esta descrição." } });
        bool ok = await repo.AtualizarAsync(id, item with { Descricao = item.Descricao.Trim() }, ct);
        return ok ? Ok(await repo.ObterPorIdAsync(id, ct)) : NotFound();
    }
}
