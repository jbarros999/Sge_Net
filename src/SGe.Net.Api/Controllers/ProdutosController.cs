using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Common;
using SGe.Net.Application.Produtos;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Produtos;

namespace SGe.Net.Api.Controllers;

[ApiController]
[Route("api/produtos")]
[ExigeRotina(12)]
public sealed class ProdutosController(ProdutoService service) : ControllerBase
{
    /// <summary>
    /// Lista produtos com busca incremental (CÓDIGO/DESCRIÇÃO), ordenação e paginação.
    /// Alimenta a tela de consulta (objLista / &lt;sge-lista&gt;) e o autocomplete da ficha.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<ProdutoListItemDto>>> Listar(
        [FromQuery] string? termo,
        [FromQuery] string ordenarPor = "descricao",
        [FromQuery] bool descendente = false,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 50,
        CancellationToken ct = default)
    {
        var filtro = new ProdutoFiltro(termo, ordenarPor, descendente, pagina, tamanho);
        return Ok(await service.ListarAsync(filtro, ct));
    }

    /// <summary>Detalhe completo do produto (objFicha / &lt;sge-ficha&gt;).</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProdutoDto>> Obter(int id, CancellationToken ct = default)
    {
        ProdutoDto? produto = await service.ObterAsync(id, ct);
        return produto is null ? NotFound() : Ok(produto);
    }

    /// <summary>Cria um produto (grava cad_produtos + estoque inicial + tabelas de preço).</summary>
    [HttpPost]
    public async Task<ActionResult<ProdutoDto>> Criar([FromBody] ProdutoInputDto dto, CancellationToken ct = default)
    {
        ProdutoDto criado = await service.CriarAsync(dto, ct);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    /// <summary>Altera os dados de um produto existente.</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProdutoDto>> Atualizar(int id, [FromBody] ProdutoInputDto dto, CancellationToken ct = default)
    {
        ProdutoDto? atualizado = await service.AtualizarAsync(id, dto, ct);
        return atualizado is null ? NotFound() : Ok(atualizado);
    }

    /// <summary>Inativa o produto (soft-delete do SGe: marca status Inativo).</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Inativar(int id, CancellationToken ct = default)
    {
        bool ok = await service.InativarAsync(id, ct);
        return ok ? NoContent() : NotFound();
    }
}
