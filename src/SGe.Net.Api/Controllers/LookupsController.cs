using Microsoft.AspNetCore.Mvc;
using SGe.Net.Application.Lookups;
using SGe.Net.Domain.Lookups;

namespace SGe.Net.Api.Controllers;

/// <summary>Lookups que alimentam os combos/autocomplete da ficha de Produto.</summary>
[ApiController]
[Route("api/lookups")]
public sealed class LookupsController(LookupService service) : ControllerBase
{
    [HttpGet("status")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> Status(CancellationToken ct = default) =>
        Ok(await service.StatusProdutoAsync(ct));

    [HttpGet("categorias")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> Categorias(CancellationToken ct = default) =>
        Ok(await service.CategoriasProdutoAsync(ct));

    [HttpGet("unidades")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> Unidades(CancellationToken ct = default) =>
        Ok(await service.UnidadesAsync(ct));

    [HttpGet("situacoes-tributarias")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> SituacoesTributarias(CancellationToken ct = default) =>
        Ok(await service.SituacoesTributariasAsync(ct));

    [HttpGet("rotinas")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> Rotinas(CancellationToken ct = default) =>
        Ok(await service.RotinasAsync(ct));

    [HttpGet("status-usuario")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> StatusUsuario(CancellationToken ct = default) =>
        Ok(await service.StatusUsuarioAsync(ct));

    [HttpGet("categorias-usuario")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> CategoriasUsuario(CancellationToken ct = default) =>
        Ok(await service.CategoriasUsuarioAsync(ct));

    [HttpGet("correntistas")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> Correntistas([FromQuery] string? termo, CancellationToken ct = default) =>
        Ok(await service.BuscarCorrentistasAsync(termo, ct));

    [HttpGet("naturezas-juridicas")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> NaturezasJuridicas(CancellationToken ct = default) =>
        Ok(await service.NaturezasJuridicasAsync(ct));

    [HttpGet("ufs")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> Ufs(CancellationToken ct = default) =>
        Ok(await service.UfsAsync(ct));

    [HttpGet("municipios")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> Municipios([FromQuery] int idUf, CancellationToken ct = default) =>
        Ok(await service.MunicipiosAsync(idUf, ct));

    [HttpGet("paises")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> Paises(CancellationToken ct = default) =>
        Ok(await service.PaisesAsync(ct));

    [HttpGet("meios-contato")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> MeiosContato(CancellationToken ct = default) =>
        Ok(await service.MeiosContatoAsync(ct));

    [HttpGet("status-correntista")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> StatusCorrentista(CancellationToken ct = default) =>
        Ok(await service.StatusCorrentistaAsync(ct));

    [HttpGet("categorias-correntista")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> CategoriasCorrentista(CancellationToken ct = default) =>
        Ok(await service.CategoriasCorrentistaAsync(ct));

    [HttpGet("formas-pagamento")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> FormasPagamento(CancellationToken ct = default) =>
        Ok(await service.FormasPagamentoAsync(ct));

    [HttpGet("formulas-pagamento")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> FormulasPagamento(CancellationToken ct = default) =>
        Ok(await service.FormulasPagamentoAsync(ct));

    [HttpGet("tabelas-preco")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> TabelasPreco(CancellationToken ct = default) =>
        Ok(await service.TabelasPrecoAsync(ct));

    [HttpGet("vendedores")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> Vendedores(CancellationToken ct = default) =>
        Ok(await service.VendedoresAsync(ct));

    [HttpGet("compradores")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> Compradores(CancellationToken ct = default) =>
        Ok(await service.CompradoresAsync(ct));

    [HttpGet("transportadores")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> Transportadores(CancellationToken ct = default) =>
        Ok(await service.TransportadoresAsync(ct));

    [HttpGet("comissoes")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> Comissoes(CancellationToken ct = default) =>
        Ok(await service.ComissoesAsync(ct));

    [HttpGet("funcionarios")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> Funcionarios(CancellationToken ct = default) =>
        Ok(await service.FuncionariosAsync(ct));

    [HttpGet("categorias-rotina")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> CategoriasRotina([FromQuery] int idRotina, CancellationToken ct = default) =>
        Ok(await service.CategoriasPorRotinaAsync(idRotina, ct));

    [HttpGet("naturezas")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> Naturezas(CancellationToken ct = default) =>
        Ok(await service.NaturezasAsync(ct));

    /// <summary>Busca de fornecedor (cad_fornecedores ⋈ cad_correntistas) — a dependência de correntistas.</summary>
    [HttpGet("fornecedores")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> Fornecedores([FromQuery] string? termo, CancellationToken ct = default) =>
        Ok(await service.BuscarFornecedoresAsync(termo, ct));

    [HttpGet("produtos")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> Produtos([FromQuery] string? termo, CancellationToken ct = default) =>
        Ok(await service.BuscarProdutosAsync(termo, ct));

    /// <summary>Preço do produto na tabela do correntista (fallback no preço base) — prefill do Pedido.</summary>
    [HttpGet("preco-produto")]
    public async Task<ActionResult<object>> PrecoProduto([FromQuery] int idProduto, [FromQuery] int idCorrentista, CancellationToken ct = default) =>
        Ok(new { preco = await service.PrecoProdutoAsync(idProduto, idCorrentista, ct) });

    [HttpGet("bancos")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> Bancos(CancellationToken ct = default) =>
        Ok(await service.BancosAsync(ct));

    [HttpGet("status-rotina")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> StatusRotina([FromQuery] int idRotina, CancellationToken ct = default) =>
        Ok(await service.StatusPorRotinaAsync(idRotina, ct));

    [HttpGet("transacoes-contabeis")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> TransacoesContabeis(CancellationToken ct = default) =>
        Ok(await service.TransacoesContabeisAsync(ct));

    [HttpGet("contas-contabeis")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> ContasContabeis(
        [FromQuery] bool somenteAnaliticas = false, CancellationToken ct = default) =>
        Ok(await service.ContasContabeisAsync(somenteAnaliticas, ct));

    [HttpGet("contas-referenciais")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> ContasReferenciais(CancellationToken ct = default) =>
        Ok(await service.ContasReferenciaisAsync(ct));

    [HttpGet("categorias-endereco")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> CategoriasEndereco(CancellationToken ct = default) =>
        Ok(await service.CategoriasEnderecoAsync(ct));

    [HttpGet("cnae")]
    public async Task<ActionResult<IReadOnlyList<ItemLookup>>> Cnae([FromQuery] string? termo, CancellationToken ct = default) =>
        Ok(await service.BuscarCnaeAsync(termo, ct));
}
