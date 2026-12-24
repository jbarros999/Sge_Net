namespace SGe.Net.Domain.Fiscal;

/// <summary>
/// Filtro da apuração fiscal: período + ajustes manuais do ICMS (espelham os campos da tdbN do
/// frmFiltroRegApuracao no legado clsRegApuracao2). Os ajustes nascem 0 (sem ajuste manual).
/// </summary>
public sealed record ApuracaoFiscalFiltro(
    string DataInicio,
    string DataFim,
    decimal OutrosDebitos = 0,
    decimal EstornoCreditos = 0,
    decimal OutrosCreditos = 0,
    decimal EstornoDebitos = 0,
    decimal SaldoCredorAnterior = 0);

/// <summary>Agregado bruto do livro fiscal por CFOP (uma linha por CFOP no período). Init-props: Dapper coage.</summary>
public sealed record CfopAgregado
{
    public string Cfop { get; init; } = "";
    public decimal ValorContabil { get; init; }
    public decimal IcmsBase { get; init; }
    public decimal IcmsValor { get; init; }
    public decimal IcmsIsentas { get; init; }
    public decimal IcmsOutras { get; init; }
    public decimal IpiBase { get; init; }
    public decimal IpiValor { get; init; }
    public decimal IpiIsentas { get; init; }
    public decimal IpiOutras { get; init; }
}

/// <summary>Linha do resumo por CFOP (faixa + valores), fiel ao clsPRegApuracaoIcms/IPI.</summary>
public sealed record LinhaResumoCfop(
    string Grupo, string Cfop, bool Entrada,
    decimal ValorContabil, decimal BaseCalc, decimal Valor, decimal Isentas, decimal Outras);

/// <summary>
/// Apuração de um tributo (ICMS ou IPI): débito = imposto das saídas; crédito = imposto das entradas.
/// Fórmulas do clsRegApuracao2.subSomatoria. Inclui o detalhamento por CFOP (Linhas).
/// </summary>
public sealed record ApuracaoTributo
{
    public decimal TotalEntradas { get; init; }   // crédito do imposto (CFOP < 5000)
    public decimal TotalSaidas { get; init; }      // débito do imposto (CFOP >= 5000)
    public decimal OutrosDebitos { get; init; }
    public decimal EstornoCreditos { get; init; }
    public decimal SubTotalDebito { get; init; }
    public decimal OutrosCreditos { get; init; }
    public decimal EstornoDebitos { get; init; }
    public decimal SaldoCredorAnterior { get; init; }
    public decimal SubTotalCredito { get; init; }
    public decimal TotalCredito { get; init; }
    public decimal SaldoDevedor { get; init; }
    public decimal ImpostoRecolher { get; init; }
    public decimal SaldoCredorApurado { get; init; }
    public bool EhSaldoCredor { get; init; }
    public IReadOnlyList<LinhaResumoCfop> Linhas { get; init; } = [];
}

/// <summary>Resultado completo: apuração ICMS + apuração IPI no período.</summary>
public sealed record ApuracaoFiscalResultado(ApuracaoTributo Icms, ApuracaoTributo Ipi, string DataInicio, string DataFim);

public interface IApuracaoFiscalRepository
{
    /// <summary>Lê arq_livrofiscal (idStatus 185) no período, agrupado por CFOP.</summary>
    Task<IReadOnlyList<CfopAgregado>> BuscarAgregadosPorCfopAsync(ApuracaoFiscalFiltro filtro, CancellationToken ct = default);
}

/// <summary>
/// Cálculo PURO da apuração (sem banco) — testável isoladamente. Recebe os agregados por CFOP e
/// produz a apuração de ICMS e IPI (faixas de CFOP + subtotais débito/crédito + imposto a recolher).
/// </summary>
public static class ApuracaoFiscalCalculo
{
    /// <summary>Entrada quando o CFOP &lt; 5000 (1/2/3xxx); saída a partir de 5000 (5/6/7xxx). Fiel ao clsRegApuracao2.</summary>
    public static bool EhEntrada(string cfop) => int.TryParse(cfop, out var n) && n < 5000;

    /// <summary>Faixa de CFOP para o resumo (clsPRegApuracaoIcms:109-116).</summary>
    public static string Faixa(string cfop)
    {
        if (!int.TryParse(cfop, out var n)) return "Outras";
        return n switch
        {
            < 2000 => "Entradas Estaduais",
            < 3000 => "Entradas Interestaduais",
            < 4000 => "Importações",
            < 6000 => "Saídas Estaduais",
            < 7000 => "Saídas Interestaduais",
            < 8000 => "Exportações",
            _ => "Outras",
        };
    }

    public static ApuracaoFiscalResultado Montar(IEnumerable<CfopAgregado> agregados, ApuracaoFiscalFiltro filtro)
    {
        var lista = agregados.ToList();

        // ICMS recebe os ajustes manuais do filtro; IPI não tem ajuste manual no legado.
        ApuracaoTributo icms = MontarTributo(
            lista.Select(a => new LinhaResumoCfop(Faixa(a.Cfop), a.Cfop, EhEntrada(a.Cfop),
                a.ValorContabil, a.IcmsBase, a.IcmsValor, a.IcmsIsentas, a.IcmsOutras)),
            filtro.OutrosDebitos, filtro.EstornoCreditos, filtro.OutrosCreditos, filtro.EstornoDebitos, filtro.SaldoCredorAnterior);

        ApuracaoTributo ipi = MontarTributo(
            lista.Select(a => new LinhaResumoCfop(Faixa(a.Cfop), a.Cfop, EhEntrada(a.Cfop),
                a.ValorContabil, a.IpiBase, a.IpiValor, a.IpiIsentas, a.IpiOutras)),
            0, 0, 0, 0, 0);

        return new ApuracaoFiscalResultado(icms, ipi, filtro.DataInicio, filtro.DataFim);
    }

    private static ApuracaoTributo MontarTributo(
        IEnumerable<LinhaResumoCfop> linhas, decimal outrosDebitos, decimal estornoCreditos,
        decimal outrosCreditos, decimal estornoDebitos, decimal saldoCredorAnterior)
    {
        // Só entram no detalhe as faixas com algum valor; ordenado por CFOP.
        var detalhe = linhas
            .Where(l => l.ValorContabil != 0 || l.Valor != 0 || l.BaseCalc != 0)
            .OrderBy(l => l.Cfop, StringComparer.Ordinal)
            .ToList();

        decimal totalEntradas = detalhe.Where(l => l.Entrada).Sum(l => l.Valor);   // crédito
        decimal totalSaidas = detalhe.Where(l => !l.Entrada).Sum(l => l.Valor);    // débito

        decimal subTotalDebito = totalSaidas + outrosDebitos + estornoCreditos;
        decimal subTotalCredito = totalEntradas + outrosCreditos + estornoDebitos;
        decimal totalCredito = subTotalCredito - saldoCredorAnterior;
        decimal saldoDevedor = subTotalCredito - subTotalDebito;
        decimal impostoRecolher = subTotalDebito > subTotalCredito ? subTotalDebito - subTotalCredito : 0;
        bool ehCredor = totalCredito > subTotalDebito;
        decimal saldoCredorApurado = ehCredor ? totalCredito - subTotalDebito : 0;

        return new ApuracaoTributo
        {
            TotalEntradas = totalEntradas,
            TotalSaidas = totalSaidas,
            OutrosDebitos = outrosDebitos,
            EstornoCreditos = estornoCreditos,
            SubTotalDebito = subTotalDebito,
            OutrosCreditos = outrosCreditos,
            EstornoDebitos = estornoDebitos,
            SaldoCredorAnterior = saldoCredorAnterior,
            SubTotalCredito = subTotalCredito,
            TotalCredito = totalCredito,
            SaldoDevedor = saldoDevedor,
            ImpostoRecolher = impostoRecolher,
            SaldoCredorApurado = saldoCredorApurado,
            EhSaldoCredor = ehCredor,
            Linhas = detalhe,
        };
    }
}
