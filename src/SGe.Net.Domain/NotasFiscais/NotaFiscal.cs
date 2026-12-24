namespace SGe.Net.Domain.NotasFiscais;

/// <summary>
/// Agregado Nota Fiscal. Concentra a totalização que no VB6 estava triplicada em
/// <c>clsPedido</c>/<c>clsNotaFiscal</c>/<c>clsNotaFiscalFornec</c> (subCalcItens).
/// Aqui é uma só regra, reusada por saída e entrada.
/// Fonte: <c>clsNotaFiscal.cls:7465-7552</c> · ver <c>docs/descoberta/03-calculos-fiscais.md §4-5</c>.
/// </summary>
public sealed class NotaFiscal
{
    /// <summary>Alíquota do INSS Produtor Rural (FUNRURAL) — 2,3%. clsNotaFiscal.cls:7533.</summary>
    public const decimal AliquotaInssProdutor = 0.023m;

    private const string CategoriaComDescontoInss = "com desc. INSS";

    private readonly List<ItemNotaFiscal> _itens = [];
    public IReadOnlyList<ItemNotaFiscal> Itens => _itens;

    public decimal Frete { get; init; }
    public decimal Seguro { get; init; }
    public decimal Despesas { get; init; }
    public decimal Desconto { get; init; }

    /// <summary>Nota de entrada (compra).</summary>
    public bool Entrada { get; init; }
    /// <summary>Nota de entrada de fornecedor.</summary>
    public bool EntradaFornecedor { get; init; }
    /// <summary>Categoria do correntista — usada na regra do INSS produtor.</summary>
    public string CategoriaCorrentista { get; init; } = "";

    public void AdicionarItem(ItemNotaFiscal item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _itens.Add(item);
    }

    /// <summary>
    /// Totaliza a nota a partir dos itens já calculados (cada item deve ter passado por
    /// <see cref="ItemNotaFiscal.CalcularImpostos"/>).
    /// </summary>
    public TotaisNotaFiscal CalcularTotais()
    {
        decimal totalProdutos = _itens.Sum(i => i.TotalProduto);
        decimal baseIcms = _itens.Sum(i => i.IcmsBaseCalculo);
        decimal valorIcms = _itens.Sum(i => i.IcmsValor);
        decimal baseIcmsSt = _itens.Sum(i => i.IcmsBaseSubstituicao);
        decimal valorIcmsSt = _itens.Sum(i => i.IcmsValorSubstituicao);
        decimal baseIpi = _itens.Sum(i => i.IpiBaseCalculo);
        decimal valorIpi = _itens.Sum(i => i.IpiValor);
        decimal basePis = _itens.Sum(i => i.PisBase);
        decimal valorPis = _itens.Sum(i => i.PisValor);
        decimal baseCofins = _itens.Sum(i => i.CofinsBase);
        decimal valorCofins = _itens.Sum(i => i.CofinsValor);

        // ICMS Isento = soma dos produtos cuja regra é isenta (clsNotaFiscal.cls:7488-7491)
        decimal icmsIsento = _itens.Where(i => i.Isento).Sum(i => i.TotalProduto);

        // Total da NF (clsNotaFiscal.cls:7516)
        decimal totalNota = totalProdutos + valorIcmsSt + valorIpi
                            + Frete + Seguro + Despesas - Desconto;

        // ICMS Outros, com piso em 0 (clsNotaFiscal.cls:7519, 7526)
        decimal icmsOutros = totalNota - icmsIsento - baseIcms;
        if (icmsOutros < 0) icmsOutros = 0;

        // INSS Produtor Rural (clsNotaFiscal.cls:7530-7539)
        decimal inssValor = 0;
        if ((Entrada || EntradaFornecedor) &&
            CategoriaCorrentista.Contains(CategoriaComDescontoInss, StringComparison.OrdinalIgnoreCase))
        {
            inssValor = totalNota * AliquotaInssProdutor;
        }

        return new TotaisNotaFiscal
        {
            TotalProdutos = totalProdutos,
            BaseIcms = baseIcms,
            ValorIcms = valorIcms,
            BaseIcmsSt = baseIcmsSt,
            ValorIcmsSt = valorIcmsSt,
            BaseIpi = baseIpi,
            ValorIpi = valorIpi,
            IcmsIsento = icmsIsento,
            IcmsOutros = icmsOutros,
            InssValor = inssValor,
            BasePis = basePis,
            ValorPis = valorPis,
            BaseCofins = baseCofins,
            ValorCofins = valorCofins,
            TotalNota = totalNota,
        };
    }
}
