using SGe.Net.Domain.Fiscal;

namespace SGe.Net.Domain.NotasFiscais;

/// <summary>
/// Item de nota fiscal com cálculo de ICMS, IPI e ICMS-ST.
///
/// Fórmulas portadas (com fidelidade) de <c>clsPedido.cls:11200</c> (subICMS, com ST),
/// <c>clsNotaFiscal.cls:7832</c> e <c>clsNotaFiscalFornec.cls:9516</c>.
/// Ver <c>SGe.net/docs/descoberta/03-calculos-fiscais.md</c>.
///
/// Diferença vs. legado: dinheiro em <see cref="decimal"/> (era <c>Single</c>/float32 no VB6).
/// "Incidência" = percentual da base de cálculo (redução de base): 100 = base cheia, 70 = 70%.
/// </summary>
public sealed class ItemNotaFiscal
{
    public int Sequencia { get; init; }
    public string Codigo { get; init; } = "";
    public string Descricao { get; init; } = "";
    public string Cfop { get; init; } = "";
    public string Cst { get; init; } = "";

    /// <summary>Valor total do produto (quantidade × preço), base de todo o cálculo.</summary>
    public decimal TotalProduto { get; init; }

    // --- Parâmetros de ICMS (percentuais) ---
    public decimal IcmsIncidencia { get; init; }
    public decimal IcmsAliquota { get; init; }
    /// <summary>IVA/MVA (Margem de Valor Agregado) para a base de ST.</summary>
    public decimal IcmsIva { get; init; }

    // --- Parâmetros de IPI (percentuais) ---
    public decimal IpiIncidencia { get; init; }
    public decimal IpiAliquota { get; init; }

    // --- Parâmetros de PIS/COFINS (percentuais; itemizados na nota — desenho do dono) ---
    public decimal PisIncidencia { get; init; }
    public decimal PisAliquota { get; init; }
    public decimal CofinsIncidencia { get; init; }
    public decimal CofinsAliquota { get; init; }

    // --- Resultados (preenchidos por CalcularImpostos) ---
    public decimal IcmsBaseCalculo { get; private set; }
    public decimal IcmsValor { get; private set; }
    public decimal IcmsBaseSubstituicao { get; private set; }
    public decimal IcmsValorSubstituicao { get; private set; }
    public decimal IpiBaseCalculo { get; private set; }
    public decimal IpiValor { get; private set; }
    public decimal PisBase { get; private set; }
    public decimal PisValor { get; private set; }
    public decimal CofinsBase { get; private set; }
    public decimal CofinsValor { get; private set; }

    /// <summary>True se a regra fiscal do item é isenta de ICMS (entra no total ICMS Isento).</summary>
    public bool Isento { get; private set; }

    /// <summary>
    /// Calcula ICMS próprio, ICMS-ST e IPI do item segundo a regra fiscal data-driven.
    /// </summary>
    public void CalcularImpostos(RegraFiscal regra)
    {
        ArgumentNullException.ThrowIfNull(regra);
        Isento = regra.Isento;

        CalcularIcmsProprio();
        CalcularIcmsSt(regra);
        CalcularIpi();
        CalcularPisCofins();
    }

    // PIS/COFINS itemizados: mesma fórmula data-driven (base = total × incidência; valor = base × alíquota).
    private void CalcularPisCofins()
    {
        if (PisAliquota > 0 && PisIncidencia > 0)
        {
            PisBase = TotalProduto / 100m * PisIncidencia;
            PisValor = PisBase / 100m * PisAliquota;
        }
        else { PisBase = 0; PisValor = 0; }

        if (CofinsAliquota > 0 && CofinsIncidencia > 0)
        {
            CofinsBase = TotalProduto / 100m * CofinsIncidencia;
            CofinsValor = CofinsBase / 100m * CofinsAliquota;
        }
        else { CofinsBase = 0; CofinsValor = 0; }
    }

    private void CalcularIcmsProprio()
    {
        // clsNotaFiscal.cls:7837-7838 — só calcula se alíquota E incidência > 0
        if (IcmsAliquota > 0 && IcmsIncidencia > 0)
        {
            IcmsBaseCalculo = TotalProduto / 100m * IcmsIncidencia;
            IcmsValor = IcmsBaseCalculo / 100m * IcmsAliquota;
        }
        else
        {
            IcmsBaseCalculo = 0;
            IcmsValor = 0;
        }
    }

    private void CalcularIcmsSt(RegraFiscal regra)
    {
        // clsPedido.cls:11224-11236 — dispara quando a regra tem ST (CST 010 / ICMSSubst='S')
        if (regra.TemIcmsSt)
        {
            IcmsBaseSubstituicao = TotalProduto + (TotalProduto * (IcmsIva / 100m));
            IcmsValorSubstituicao = IcmsBaseSubstituicao * (IcmsAliquota / 100m) - IcmsValor;
        }
        else
        {
            IcmsBaseSubstituicao = 0;
            IcmsValorSubstituicao = 0;
        }
    }

    private void CalcularIpi()
    {
        // clsNotaFiscal.cls:7858-7859 — mesma estrutura do ICMS
        if (IpiAliquota > 0 && IpiIncidencia > 0)
        {
            IpiBaseCalculo = TotalProduto / 100m * IpiIncidencia;
            IpiValor = IpiBaseCalculo / 100m * IpiAliquota;
        }
        else
        {
            IpiBaseCalculo = 0;
            IpiValor = 0;
        }
    }
}
