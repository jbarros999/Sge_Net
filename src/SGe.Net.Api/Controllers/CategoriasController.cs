using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Domain.Cadastros;
using SGe.Net.Domain.Common;

namespace SGe.Net.Api.Controllers;

/// <summary>Cadastro auxiliar: Categorias (cad_categorias, multi-rotina).</summary>
[ApiController]
[Route("api/categorias")]
[ExigeRotina(15)]
public sealed class CategoriasController(ICategoriaRepository repo) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<Categoria>>> Listar(
        [FromQuery] string? termo, [FromQuery] string ordenarPor = "descricao",
        [FromQuery] bool descendente = false, [FromQuery] int pagina = 1, [FromQuery] int tamanho = 50,
        CancellationToken ct = default) =>
        Ok(await repo.ListarAsync(new CadastroFiltro(termo, ordenarPor, descendente, pagina, tamanho), ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Categoria>> Obter(int id, CancellationToken ct = default)
    {
        var item = await repo.ObterPorIdAsync(id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<Categoria>> Criar([FromBody] Categoria item, CancellationToken ct = default)
    {
        var erro = Validar(item);
        if (erro is not null) return BadRequest(new { erros = new[] { erro } });
        if (await repo.DescricaoExisteAsync(item.Descricao, item.IdRotina, 0, ct))
            return Conflict(new { erros = new[] { "Já existe uma categoria com esta descrição nesta rotina." } });
        int id = await repo.CriarAsync(item, ct);
        return CreatedAtAction(nameof(Obter), new { id }, await repo.ObterPorIdAsync(id, ct));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<Categoria>> Atualizar(int id, [FromBody] Categoria item, CancellationToken ct = default)
    {
        var erro = Validar(item);
        if (erro is not null) return BadRequest(new { erros = new[] { erro } });
        if (await repo.DescricaoExisteAsync(item.Descricao, item.IdRotina, id, ct))
            return Conflict(new { erros = new[] { "Já existe uma categoria com esta descrição nesta rotina." } });
        bool ok = await repo.AtualizarAsync(id, item, ct);
        return ok ? Ok(await repo.ObterPorIdAsync(id, ct)) : NotFound();
    }

    private static string? Validar(Categoria i) =>
        string.IsNullOrWhiteSpace(i.Descricao) ? "A descrição é obrigatória." : null;
}
