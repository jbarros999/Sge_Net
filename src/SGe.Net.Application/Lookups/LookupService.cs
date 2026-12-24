using SGe.Net.Domain.Lookups;
using SGe.Net.Domain.Precos;

namespace SGe.Net.Application.Lookups;

/// <summary>Use cases dos lookups da ficha de Produto (combos + autocomplete de fornecedor).</summary>
public sealed class LookupService(ILookupRepository repositorio, ITabelaPrecoRepository precos)
{
    /// <summary>Preço do produto na tabela do correntista (fallback no preço base). Pedido.</summary>
    public Task<decimal> PrecoProdutoAsync(int idProduto, int idCorrentista, CancellationToken ct = default) =>
        precos.PrecoParaCorrentistaAsync(idProduto, idCorrentista, ct);

    public Task<IReadOnlyList<ItemLookup>> StatusProdutoAsync(CancellationToken ct = default) =>
        repositorio.StatusProdutoAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> CategoriasProdutoAsync(CancellationToken ct = default) =>
        repositorio.CategoriasProdutoAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> UnidadesAsync(CancellationToken ct = default) =>
        repositorio.UnidadesAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> SituacoesTributariasAsync(CancellationToken ct = default) =>
        repositorio.SituacoesTributariasAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> RotinasAsync(CancellationToken ct = default) =>
        repositorio.RotinasAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> BuscarFornecedoresAsync(string? termo, CancellationToken ct = default) =>
        repositorio.BuscarFornecedoresAsync(termo, 200, ct);

    public Task<IReadOnlyList<ItemLookup>> BuscarProdutosAsync(string? termo, CancellationToken ct = default) =>
        repositorio.BuscarProdutosAsync(termo, 1000, ct);

    public Task<IReadOnlyList<ItemLookup>> BancosAsync(CancellationToken ct = default) => repositorio.BancosAsync(ct);
    public Task<IReadOnlyList<ItemLookup>> StatusPorRotinaAsync(int idRotina, CancellationToken ct = default) =>
        repositorio.StatusPorRotinaAsync(idRotina, ct);

    public Task<IReadOnlyList<ItemLookup>> StatusUsuarioAsync(CancellationToken ct = default) =>
        repositorio.StatusUsuarioAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> CategoriasUsuarioAsync(CancellationToken ct = default) =>
        repositorio.CategoriasUsuarioAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> BuscarCorrentistasAsync(string? termo, CancellationToken ct = default) =>
        repositorio.BuscarCorrentistasAsync(termo, 200, ct);

    public Task<IReadOnlyList<ItemLookup>> NaturezasJuridicasAsync(CancellationToken ct = default) =>
        repositorio.NaturezasJuridicasAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> UfsAsync(CancellationToken ct = default) => repositorio.UfsAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> MunicipiosAsync(int idUf, CancellationToken ct = default) =>
        repositorio.MunicipiosAsync(idUf, ct);

    public Task<IReadOnlyList<ItemLookup>> PaisesAsync(CancellationToken ct = default) => repositorio.PaisesAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> MeiosContatoAsync(CancellationToken ct = default) =>
        repositorio.MeiosContatoAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> StatusCorrentistaAsync(CancellationToken ct = default) =>
        repositorio.StatusCorrentistaAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> CategoriasCorrentistaAsync(CancellationToken ct = default) =>
        repositorio.CategoriasCorrentistaAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> FormasPagamentoAsync(CancellationToken ct = default) =>
        repositorio.FormasPagamentoAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> FormulasPagamentoAsync(CancellationToken ct = default) =>
        repositorio.FormulasPagamentoAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> TabelasPrecoAsync(CancellationToken ct = default) =>
        repositorio.TabelasPrecoAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> VendedoresAsync(CancellationToken ct = default) =>
        repositorio.VendedoresAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> CompradoresAsync(CancellationToken ct = default) =>
        repositorio.CompradoresAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> TransportadoresAsync(CancellationToken ct = default) =>
        repositorio.TransportadoresAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> ComissoesAsync(CancellationToken ct = default) =>
        repositorio.ComissoesAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> FuncionariosAsync(CancellationToken ct = default) =>
        repositorio.FuncionariosAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> CategoriasPorRotinaAsync(int idRotina, CancellationToken ct = default) =>
        repositorio.CategoriasPorRotinaAsync(idRotina, ct);

    public Task<IReadOnlyList<ItemLookup>> NaturezasAsync(CancellationToken ct = default) =>
        repositorio.NaturezasAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> TransacoesContabeisAsync(CancellationToken ct = default) =>
        repositorio.TransacoesContabeisAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> ContasContabeisAsync(bool somenteAnaliticas = false, CancellationToken ct = default) =>
        repositorio.ContasContabeisAsync(somenteAnaliticas, ct);

    public Task<IReadOnlyList<ItemLookup>> ContasReferenciaisAsync(CancellationToken ct = default) =>
        repositorio.ContasReferenciaisAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> CategoriasEnderecoAsync(CancellationToken ct = default) =>
        repositorio.CategoriasEnderecoAsync(ct);

    public Task<IReadOnlyList<ItemLookup>> BuscarCnaeAsync(string? termo, CancellationToken ct = default) =>
        repositorio.BuscarCnaeAsync(termo, 50, ct);
}
