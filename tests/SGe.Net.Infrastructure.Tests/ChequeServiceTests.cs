using SGe.Net.Application.Cheques;
using SGe.Net.Application.Common;
using SGe.Net.Domain.Cheques;
using SGe.Net.Domain.Common;

namespace SGe.Net.Infrastructure.Tests;

public sealed class ChequeServiceTests
{
    [Fact]
    public async Task LiquidarLoteAsync_DeduplicatesIdsAndUsesTheRequestedDate()
    {
        var repository = new FakeChequeRepository();
        var service = new ChequeService(repository);
        long date = new DateTimeOffset(DateTime.Today).ToUnixTimeSeconds();

        await service.LiquidarLoteAsync([12, 12, 15], date);

        Assert.Equal(new[] { 12, 15 }, repository.Liquidacao?.Ids);
        Assert.Equal(date, repository.Liquidacao?.DataCompensacao);
        Assert.Equal(18, repository.Liquidacao?.IdStatusLiquidado);
    }

    [Fact]
    public async Task LiquidarLoteAsync_RejectsEmptySelectionBeforeCallingRepository()
    {
        var repository = new FakeChequeRepository();
        var service = new ChequeService(repository);

        await Assert.ThrowsAsync<ValidacaoException>(() => service.LiquidarLoteAsync([], 1));

        Assert.Null(repository.Liquidacao);
    }

    [Fact]
    public async Task CriarAsync_RequiresTheLiquidationActionForDiscountedStatus()
    {
        var service = new ChequeService(new FakeChequeRepository());

        await Assert.ThrowsAsync<ValidacaoException>(() => service.CriarAsync(new ChequeDetalhe
        {
            IdStatus = ChequeDetalhe.StatusDescontado,
            NumeroCheque = "123",
            Valor = 100,
        }));
    }

    [Fact]
    public async Task CriarAsync_RequiresTheLiquidationActionForConfiguredLiquidadoStatus()
    {
        var repository = new FakeChequeRepository { StatusLiquidadoId = 18 };
        var service = new ChequeService(repository);

        await Assert.ThrowsAsync<ValidacaoException>(() => service.CriarAsync(new ChequeDetalhe
        {
            IdStatus = 18,
            NumeroCheque = "123",
            Valor = 100,
        }));
    }

    private sealed class FakeChequeRepository : IChequeRepository
    {
        public ChequeLiquidacaoInput? Liquidacao { get; private set; }
        public int StatusLiquidadoId { get; init; } = 18;

        public Task<PagedResult<ChequeListItem>> ListarAsync(ChequeFiltro filtro, CancellationToken ct = default) =>
            throw new NotImplementedException();

        public Task<ChequeDetalhe?> ObterAsync(int id, CancellationToken ct = default) =>
            Task.FromResult<ChequeDetalhe?>(null);

        public Task<int> ObterStatusLiquidadoIdAsync(CancellationToken ct = default) =>
            Task.FromResult(StatusLiquidadoId);

        public Task<int> CriarAsync(ChequeDetalhe cheque, CancellationToken ct = default) =>
            throw new NotImplementedException();

        public Task<bool> AtualizarAsync(int id, ChequeDetalhe cheque, CancellationToken ct = default) =>
            throw new NotImplementedException();

        public Task<IReadOnlyList<ChequeLiquidacaoFalha>> LiquidarLoteAsync(
            ChequeLiquidacaoInput liquidacao, CancellationToken ct = default)
        {
            Liquidacao = liquidacao;
            return Task.FromResult<IReadOnlyList<ChequeLiquidacaoFalha>>([]);
        }
    }
}
