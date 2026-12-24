using SGe.Net.Domain.Fiscal;

namespace SGe.Net.Domain.Tests;

/// <summary>
/// Apuração fiscal ICMS/IPI — porta as fórmulas do legado clsRegApuracao2.subSomatoria (débito das
/// saídas vs crédito das entradas, saldo devedor/credor, imposto a recolher) e as faixas de CFOP do
/// clsPRegApuracaoIcms. Cálculo puro, sem banco.
/// </summary>
public class ApuracaoFiscalTests
{
    private static CfopAgregado Linha(string cfop, decimal total, decimal icms, decimal ipi = 0) => new()
    {
        Cfop = cfop,
        ValorContabil = total,
        IcmsBase = total,
        IcmsValor = icms,
        IpiBase = total,
        IpiValor = ipi,
    };

    private static readonly ApuracaoFiscalFiltro SemAjuste = new("2010-01-01", "2010-12-31");

    [Theory]
    [InlineData("1101", true)]   // entrada estadual
    [InlineData("2101", true)]   // entrada interestadual
    [InlineData("3101", true)]   // importação
    [InlineData("5101", false)]  // saída estadual
    [InlineData("6101", false)]  // saída interestadual
    [InlineData("7101", false)]  // exportação
    public void EhEntrada_SeparaPorFaixaDe5000(string cfop, bool esperado) =>
        Assert.Equal(esperado, ApuracaoFiscalCalculo.EhEntrada(cfop));

    [Theory]
    [InlineData("1101", "Entradas Estaduais")]
    [InlineData("2202", "Entradas Interestaduais")]
    [InlineData("3101", "Importações")]
    [InlineData("5102", "Saídas Estaduais")]
    [InlineData("6108", "Saídas Interestaduais")]
    [InlineData("7101", "Exportações")]
    public void Faixa_ClassificaCfop(string cfop, string grupo) =>
        Assert.Equal(grupo, ApuracaoFiscalCalculo.Faixa(cfop));

    [Fact] // Débito > Crédito → imposto a recolher; sem saldo credor.
    public void Apuracao_SaidaMaiorQueEntrada_GeraImpostoARecolher()
    {
        var dados = new[] { Linha("5101", 1000m, 180m), Linha("1101", 500m, 50m) };

        var r = ApuracaoFiscalCalculo.Montar(dados, SemAjuste).Icms;

        Assert.Equal(180m, r.TotalSaidas);      // débito
        Assert.Equal(50m, r.TotalEntradas);     // crédito
        Assert.Equal(180m, r.SubTotalDebito);
        Assert.Equal(50m, r.SubTotalCredito);
        Assert.Equal(130m, r.ImpostoRecolher);  // 180 - 50
        Assert.False(r.EhSaldoCredor);
        Assert.Equal(0m, r.SaldoCredorApurado);
    }

    [Fact] // Crédito > Débito → saldo credor a transportar; imposto a recolher zero.
    public void Apuracao_EntradaMaiorQueSaida_GeraSaldoCredor()
    {
        var dados = new[] { Linha("5101", 1000m, 50m), Linha("1101", 2000m, 200m) };

        var r = ApuracaoFiscalCalculo.Montar(dados, SemAjuste).Icms;

        Assert.Equal(50m, r.TotalSaidas);
        Assert.Equal(200m, r.TotalEntradas);
        Assert.Equal(0m, r.ImpostoRecolher);
        Assert.True(r.EhSaldoCredor);
        Assert.Equal(150m, r.SaldoCredorApurado);   // 200 - 50
        Assert.Equal(150m, r.SaldoDevedor);          // subtotalCred - subtotalDebt (rótulo do legado)
    }

    [Fact] // Ajustes manuais entram no débito/crédito (Outros Débitos + Estorno de Crédito = débito).
    public void Apuracao_AjustesManuais_SomamNosSubtotais()
    {
        var dados = new[] { Linha("5101", 1000m, 100m), Linha("1101", 1000m, 100m) };
        var filtro = SemAjuste with { OutrosDebitos = 30m, EstornoCreditos = 20m, OutrosCreditos = 10m, EstornoDebitos = 5m };

        var r = ApuracaoFiscalCalculo.Montar(dados, filtro).Icms;

        Assert.Equal(150m, r.SubTotalDebito);   // 100 saída + 30 outros + 20 estorno crédito
        Assert.Equal(115m, r.SubTotalCredito);  // 100 entrada + 10 outros + 5 estorno débito
        Assert.Equal(35m, r.ImpostoRecolher);   // 150 - 115
    }

    [Fact] // IPI apura em paralelo ao ICMS, sem ajuste manual.
    public void Apuracao_Ipi_DebitoMenosCredito()
    {
        var dados = new[] { Linha("5101", 1000m, 0m, ipi: 50m), Linha("1101", 800m, 0m, ipi: 30m) };

        var r = ApuracaoFiscalCalculo.Montar(dados, SemAjuste).Ipi;

        Assert.Equal(50m, r.TotalSaidas);
        Assert.Equal(30m, r.TotalEntradas);
        Assert.Equal(20m, r.ImpostoRecolher);
    }

    [Fact] // O detalhe por CFOP só inclui linhas com movimento e marca entrada/saída.
    public void Detalhe_IncluiCfopComMovimento_EClassificaFaixa()
    {
        var dados = new[] { Linha("5102", 1000m, 100m), Linha("1101", 500m, 50m) };

        var icms = ApuracaoFiscalCalculo.Montar(dados, SemAjuste).Icms;

        Assert.Equal(2, icms.Linhas.Count);
        var saida = icms.Linhas.Single(l => l.Cfop == "5102");
        Assert.False(saida.Entrada);
        Assert.Equal("Saídas Estaduais", saida.Grupo);
        Assert.Equal(100m, saida.Valor);
    }
}
