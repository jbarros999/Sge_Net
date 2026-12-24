namespace SGe.Net.Domain.Produtos;

/// <summary>
/// Produto — espelho de <c>cad_produtos</c> (subconjunto relevante das 64 colunas).
/// Traz os <b>defaults fiscais embutidos</b> (ICMS/IPI/IVA + idSitTrib) que o item de
/// pedido/nota herda na digitação. Dinheiro/quantidade em <see cref="decimal"/>
/// (legado usa float). Datas Unix (int) ficam para depois.
/// </summary>
public sealed class Produto
{
    public int Id { get; init; }
    public string Codigo { get; init; } = "";
    public string DescricaoEstoque { get; init; } = "";
    public string DescricaoNotaFiscal { get; init; } = "";
    public string CodigoBarras { get; init; } = "";

    // Classificação fiscal
    public string Ncm { get; init; } = "";
    public string CodigoFiscal { get; init; } = "";
    public int IdSituacaoTributaria { get; init; }

    // Unidades / categoria / fornecedor
    public int IdUnidadeVolume { get; init; }
    public int IdUnidadeEmbalagem { get; init; }
    public int IdCategoria { get; init; }
    public int IdFornecedor { get; init; }
    public int IdStatus { get; init; }
    public string StatusDescricao { get; init; } = "";

    // Preços e margens
    public decimal PrecoCusto { get; init; }
    public decimal CustoMedio { get; init; }
    public decimal PrecoVenda { get; init; }
    public decimal PrecoMinimo { get; init; }
    public decimal PrecoMaximo { get; init; }
    public decimal Margem { get; init; }

    // Estoque
    public decimal QuantidadeEstoque { get; init; }
    public decimal EstoqueMinimo { get; init; }
    public decimal EstoqueMaximo { get; init; }

    // Defaults fiscais embutidos (herdados pelo item)
    public decimal IcmsAliquota { get; init; }
    public decimal IcmsIncidencia { get; init; }
    public decimal IpiAliquota { get; init; }
    public decimal IpiIncidencia { get; init; }
    public decimal MargemValorAgregado { get; init; }  // IVA/MVA para ST
    public decimal AliquotaIcmsSt { get; init; }
    public decimal PercentualReducaoSt { get; init; }

    //Matéria Prima
    public bool EhProdutoAcabado { get; init; }
    public bool EhMateriaPrima { get; init; }
}
