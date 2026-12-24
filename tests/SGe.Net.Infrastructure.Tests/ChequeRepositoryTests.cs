using SGe.Net.Domain.Cheques;
using SGe.Net.Infrastructure.Cheques;

namespace SGe.Net.Infrastructure.Tests;

public sealed class ChequeRepositoryTests
{
    private static string? Conn => Environment.GetEnvironmentVariable("SGE_SELECT_CONN");

    [SkippableFact]
    public async Task ListarEObter_ExecutamConsultasDeOrigemDoCheque()
    {
        Skip.If(string.IsNullOrWhiteSpace(Conn), "SGE_SELECT_CONN não definida.");
        var repo = new ChequeRepository(Conn!);

        var pagina = await repo.ListarAsync(new ChequeFiltro(Tamanho: 10));

        Assert.True(pagina.Total > 0);
        Assert.NotEmpty(pagina.Itens);
        var cheque = pagina.Itens[0];
        var detalhe = await repo.ObterAsync(cheque.Id);

        Assert.NotNull(detalhe);
        Assert.Equal(cheque.Id, detalhe!.Id);
        Assert.Equal(cheque.PedidoOrigem, detalhe.PedidoOrigem);
    }
}
