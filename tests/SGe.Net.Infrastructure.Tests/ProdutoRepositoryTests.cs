using SGe.Net.Domain.Produtos;
using SGe.Net.Infrastructure.Produtos;

namespace SGe.Net.Infrastructure.Tests;

/// <summary>
/// Integração contra <c>sge_select.cad_produtos</c> (220 produtos reais).
/// Valida mapeamento, paginação, busca incremental e detalhe.
/// </summary>
public class ProdutoRepositoryTests
{
    private static string? Conn => Environment.GetEnvironmentVariable("SGE_SELECT_CONN");

    private static ProdutoRepository? CriarRepo() =>
        string.IsNullOrWhiteSpace(Conn) ? null : new ProdutoRepository(Conn);

    [SkippableFact]
    public async Task Listar_RetornaProdutosPaginados()
    {
        var repo = CriarRepo();
        Skip.If(repo is null, "SGE_SELECT_CONN não definida.");

        var page = await repo!.ListarAsync(new ProdutoFiltro(Tamanho: 10));

        Assert.True(page.Total > 0, "deve haver produtos no sge_select");
        Assert.True(page.Itens.Count <= 10);
        Assert.All(page.Itens, p => Assert.False(string.IsNullOrWhiteSpace(p.DescricaoEstoque)));
    }

    [SkippableFact]
    public async Task Listar_ComTermo_Filtra()
    {
        var repo = CriarRepo();
        Skip.If(repo is null, "SGE_SELECT_CONN não definida.");

        // pega um produto qualquer e usa parte da descrição como termo
        var baseProd = (await repo!.ListarAsync(new ProdutoFiltro(Tamanho: 1))).Itens.FirstOrDefault();
        Skip.If(baseProd is null, "sem produtos para basear o filtro.");

        string termo = baseProd!.DescricaoEstoque.Trim().Split(' ')[0];
        Skip.If(termo.Length < 2, "termo muito curto.");

        var page = await repo.ListarAsync(new ProdutoFiltro(Termo: termo, Tamanho: 50));

        Assert.True(page.Total >= 1);
        Assert.Contains(page.Itens, p =>
            p.DescricaoEstoque.Contains(termo, StringComparison.OrdinalIgnoreCase) ||
            p.Codigo.Contains(termo, StringComparison.OrdinalIgnoreCase));
    }

    [SkippableFact]
    public async Task Obter_PorId_RetornaDetalhe()
    {
        var repo = CriarRepo();
        Skip.If(repo is null, "SGE_SELECT_CONN não definida.");

        var primeiro = (await repo!.ListarAsync(new ProdutoFiltro(Tamanho: 1))).Itens.First();
        Produto? detalhe = await repo.ObterPorIdAsync(primeiro.Id);

        Assert.NotNull(detalhe);
        Assert.Equal(primeiro.Id, detalhe!.Id);
        Assert.False(string.IsNullOrWhiteSpace(detalhe.DescricaoEstoque));
    }

    [SkippableFact]
    public async Task Obter_IdInexistente_RetornaNull()
    {
        var repo = CriarRepo();
        Skip.If(repo is null, "SGE_SELECT_CONN não definida.");

        Assert.Null(await repo!.ObterPorIdAsync(int.MaxValue));
    }
}
