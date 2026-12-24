using SGe.Net.Domain.Fiscal;
using SGe.Net.Domain.NotasFiscais;

namespace SGe.Net.Domain.Tests;

/// <summary>
/// Casos de teste portados de <c>SGe.net/docs/descoberta/03-calculos-fiscais.md</c>.
/// Cada regra fiscal do VB6 (com citação arquivo:linha) vira aqui um teste executável.
/// </summary>
public class CalculoFiscalTests
{
    // Regras fiscais data-driven (espelho de tab_sittrib)
    private static readonly RegraFiscal Cst000 = new("000", Isento: false, TemIcms: true, TemIcmsSt: false, TemIpi: true);
    private static readonly RegraFiscal Cst010 = new("010", Isento: false, TemIcms: true, TemIcmsSt: true, TemIpi: false);
    private static readonly RegraFiscal Cst040 = new("040", Isento: true, TemIcms: false, TemIcmsSt: false, TemIpi: false);

    // ---------- §1 ICMS por item ----------

    [Fact] // Caso de teste 1 — base cheia
    public void Icms_BaseCheia_Incidencia100()
    {
        var item = new ItemNotaFiscal { TotalProduto = 1000m, IcmsIncidencia = 100m, IcmsAliquota = 18m };
        item.CalcularImpostos(Cst000);

        Assert.Equal(1000m, item.IcmsBaseCalculo);
        Assert.Equal(180m, item.IcmsValor);
    }

    [Fact] // Caso de teste 2 — base reduzida
    public void Icms_BaseReduzida_Incidencia70()
    {
        var item = new ItemNotaFiscal { TotalProduto = 1000m, IcmsIncidencia = 70m, IcmsAliquota = 18m };
        item.CalcularImpostos(Cst000);

        Assert.Equal(700m, item.IcmsBaseCalculo);
        Assert.Equal(126m, item.IcmsValor);
    }

    [Fact] // Caso de teste 3 — sem incidência
    public void Icms_SemIncidencia_Zera()
    {
        var item = new ItemNotaFiscal { TotalProduto = 1000m, IcmsIncidencia = 0m, IcmsAliquota = 18m };
        item.CalcularImpostos(Cst000);

        Assert.Equal(0m, item.IcmsBaseCalculo);
        Assert.Equal(0m, item.IcmsValor);
    }

    // ---------- §2 IPI por item ----------

    [Fact]
    public void Ipi_BaseCheia()
    {
        var item = new ItemNotaFiscal { TotalProduto = 1000m, IpiIncidencia = 100m, IpiAliquota = 5m };
        item.CalcularImpostos(Cst000);

        Assert.Equal(1000m, item.IpiBaseCalculo);
        Assert.Equal(50m, item.IpiValor);
    }

    // ---------- §3 ICMS-ST (CST 010, dirigido por tab_sittrib.ICMSSubst) ----------

    [Fact]
    public void IcmsSt_Cst010_ComIva()
    {
        var item = new ItemNotaFiscal
        {
            TotalProduto = 1000m,
            IcmsIncidencia = 100m,
            IcmsAliquota = 18m,
            IcmsIva = 40m,
        };
        item.CalcularImpostos(Cst010);

        Assert.Equal(180m, item.IcmsValor);                 // ICMS próprio
        Assert.Equal(1400m, item.IcmsBaseSubstituicao);     // 1000 + 1000*0,40
        Assert.Equal(72m, item.IcmsValorSubstituicao);      // 1400*0,18 - 180 = 252 - 180
    }

    [Fact]
    public void IcmsSt_NaoDispara_SemFlag()
    {
        var item = new ItemNotaFiscal { TotalProduto = 1000m, IcmsIncidencia = 100m, IcmsAliquota = 18m, IcmsIva = 40m };
        item.CalcularImpostos(Cst000); // sem ST

        Assert.Equal(0m, item.IcmsBaseSubstituicao);
        Assert.Equal(0m, item.IcmsValorSubstituicao);
    }

    // ---------- §4 Totalização da NF ----------

    [Fact]
    public void Totalizacao_ComFreteEDesconto()
    {
        var item = new ItemNotaFiscal { TotalProduto = 1000m, IcmsIncidencia = 100m, IcmsAliquota = 18m };
        item.CalcularImpostos(Cst000);

        var nota = new NotaFiscal { Frete = 50m, Desconto = 30m };
        nota.AdicionarItem(item);

        var t = nota.CalcularTotais();

        Assert.Equal(1000m, t.BaseIcms);
        Assert.Equal(180m, t.ValorIcms);
        Assert.Equal(1020m, t.TotalNota);   // 1000 + 50 - 30
        Assert.Equal(20m, t.IcmsOutros);    // 1020 - 0 - 1000
    }

    [Fact]
    public void Totalizacao_ComItemIsento()
    {
        var tributado = new ItemNotaFiscal { TotalProduto = 1000m, IcmsIncidencia = 100m, IcmsAliquota = 18m };
        tributado.CalcularImpostos(Cst000);

        var isento = new ItemNotaFiscal { TotalProduto = 500m };
        isento.CalcularImpostos(Cst040);

        var nota = new NotaFiscal();
        nota.AdicionarItem(tributado);
        nota.AdicionarItem(isento);

        var t = nota.CalcularTotais();

        Assert.Equal(1500m, t.TotalProdutos);
        Assert.Equal(500m, t.IcmsIsento);
        Assert.Equal(1000m, t.BaseIcms);
        Assert.Equal(1500m, t.TotalNota);
        Assert.Equal(0m, t.IcmsOutros);     // 1500 - 500 - 1000
    }

    // ---------- §5 INSS Produtor Rural ----------

    [Fact]
    public void Inss_Entrada_CategoriaComDesconto()
    {
        var item = new ItemNotaFiscal { TotalProduto = 10000m };
        item.CalcularImpostos(Cst040); // sem ICMS

        var nota = new NotaFiscal { Entrada = true, CategoriaCorrentista = "Produtor com desc. INSS" };
        nota.AdicionarItem(item);

        var t = nota.CalcularTotais();

        Assert.Equal(10000m, t.TotalNota);
        Assert.Equal(230m, t.InssValor);    // 10000 * 2,3%
    }

    [Fact]
    public void Inss_NaoAplica_SaidaNormal()
    {
        var item = new ItemNotaFiscal { TotalProduto = 10000m };
        item.CalcularImpostos(Cst040);

        var nota = new NotaFiscal { Entrada = false, CategoriaCorrentista = "Cliente comum" };
        nota.AdicionarItem(item);

        Assert.Equal(0m, nota.CalcularTotais().InssValor);
    }
}
