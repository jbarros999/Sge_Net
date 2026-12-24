using SGe.Net.Domain.Fiscal;
using SGe.Net.Domain.NotasFiscais;
using SGe.Net.Infrastructure.Fiscal;

namespace SGe.Net.Infrastructure.Tests;

/// <summary>
/// Teste de integração contra o MySQL real (banco de validação <c>sge_select</c>).
/// Lê a <c>tab_sittrib</c> de verdade e confirma que as regras data-driven dirigem o cálculo.
///
/// Connection string vem da env var <c>SGE_SELECT_CONN</c> (sem segredo no repo).
/// Se ausente/indisponível, os testes se auto-pulam (Skip) — não quebram CI sem banco.
/// </summary>
public class RegrasFiscaisRepositoryTests
{
    private static string? Conn => Environment.GetEnvironmentVariable("SGE_SELECT_CONN");

    private static RegrasFiscaisRepository? CriarRepo() =>
        string.IsNullOrWhiteSpace(Conn) ? null : new RegrasFiscaisRepository(Conn);

    [SkippableFact]
    public void Cst010_TemStEDispara_NaTabSitTribReal()
    {
        var repo = CriarRepo();
        Skip.If(repo is null, "SGE_SELECT_CONN não definida — pulando teste de integração.");

        RegraFiscal? regra = repo!.ObterPorCst("010");

        Assert.NotNull(regra);
        Assert.True(regra!.TemIcmsSt);   // tab_sittrib: ICMSSubst='S'
        Assert.False(regra.Isento);      // Isento='N'
    }

    [SkippableFact]
    public void Cst040_EhIsento_NaTabSitTribReal()
    {
        var repo = CriarRepo();
        Skip.If(repo is null, "SGE_SELECT_CONN não definida.");

        RegraFiscal? regra = repo!.ObterPorCst("040");

        Assert.NotNull(regra);
        Assert.True(regra!.Isento);      // tab_sittrib: Isento='S'
    }

    [SkippableFact]
    public void Fluxo_CompletoComRegraReal_CalculaStCorreto()
    {
        var repo = CriarRepo();
        Skip.If(repo is null, "SGE_SELECT_CONN não definida.");

        // Regra real do banco dirige o cálculo do item — pilar fiscal ponta a ponta
        RegraFiscal regra = repo!.ObterPorCst("010")!;
        var item = new ItemNotaFiscal
        {
            TotalProduto = 1000m,
            IcmsIncidencia = 100m,
            IcmsAliquota = 18m,
            IcmsIva = 40m,
        };
        item.CalcularImpostos(regra);

        Assert.Equal(180m, item.IcmsValor);
        Assert.Equal(1400m, item.IcmsBaseSubstituicao);
        Assert.Equal(72m, item.IcmsValorSubstituicao);
    }
}
