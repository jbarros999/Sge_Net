using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Common;
using SGe.Net.Application.Precos;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Precos;

namespace SGe.Net.Api.Controllers;

/// <summary>Cadastro de Tabelas de Preço (preços por produto, derivados de custo × margem). Rotina 79.</summary>
[ApiController]
[Route("api/tabelas-preco")]
[ExigeRotina(79)]
public sealed class TabelasPrecoController(TabelaPrecoService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<TabelaPrecoListItemDto>>> Listar(
        [FromQuery] string? termo,
        [FromQuery] string ordenarPor = "descricao",
        [FromQuery] bool descendente = false,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 50,
        CancellationToken ct = default)
    {
        var filtro = new TabelaPrecoFiltro(termo, ordenarPor, descendente, pagina, tamanho);
        return Ok(await service.ListarAsync(filtro, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TabelaPrecoDetalheDto>> Obter(int id, CancellationToken ct = default)
    {
        TabelaPrecoDetalheDto? t = await service.ObterAsync(id, ct);
        return t is null ? NotFound() : Ok(t);
    }

    /// <summary>Carrega os produtos de uma categoria como itens-base (CustoMedio/PrecoVenda) p/ a ficha.</summary>
    [HttpGet("produtos-categoria/{idCategoria:int}")]
    public async Task<ActionResult<IReadOnlyList<ItemPrecoDto>>> ProdutosCategoria(int idCategoria, CancellationToken ct = default) =>
        Ok(await service.ProdutosDaCategoriaAsync(idCategoria, ct));

    [HttpPost]
    public async Task<ActionResult<TabelaPrecoDetalheDto>> Criar([FromBody] TabelaPrecoInputDto dto, CancellationToken ct = default)
    {
        TabelaPrecoDetalheDto criado = await service.CriarAsync(dto, ct);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TabelaPrecoDetalheDto>> Atualizar(int id, [FromBody] TabelaPrecoInputDto dto, CancellationToken ct = default)
    {
        TabelaPrecoDetalheDto? atualizado = await service.AtualizarAsync(id, dto, ct);
        return atualizado is null ? NotFound() : Ok(atualizado);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Inativar(int id, CancellationToken ct = default)
    {
        bool ok = await service.InativarAsync(id, ct);
        return ok ? NoContent() : NotFound();
    }
}
