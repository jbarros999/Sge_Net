namespace SGe.Net.Domain.Produtos;

/// <summary>
/// Dados de escrita de um produto (criar/alterar) — espelha o que o <c>funSave</c> do SGe
/// grava em <c>cad_produtos</c>, restrito às colunas do core (sem as colunas específicas de
/// cliente, ex.: processo industrial Rosset). <c>idProduto</c> é auto_increment;
/// <c>QuantEstoque</c> é derivada de movimento (não se escreve aqui); <c>idGUID</c> e
/// <c>DataCadastro</c> são definidos pela Infrastructure no insert.
/// </summary>
public sealed record ProdutoGravacao
{
    /// <summary>Código do produto. Vazio = autogerado (recebe o próprio idProduto), como no legado.</summary>
    public string Codigo { get; init; } = "";
    public string DescricaoEstoque { get; init; } = "";
    public string DescricaoNotaFiscal { get; init; } = "";
    public string CodigoBarras { get; init; } = "";
    public string CodigoFiscal { get; init; } = "";
    public string Ncm { get; init; } = "";
    public string Observacao { get; init; } = "";

    // Status / classificação / vínculos
    public int IdStatus { get; init; } = StatusAtivo;
    public int IdCategoria { get; init; }
    public int IdSituacaoTributaria { get; init; }
    public int IdUnidadeVolume { get; init; }
    public int IdUnidadeEmbalagem { get; init; }
    public int IdFornecedor { get; init; }

    // Situações fiscais PIS/COFINS/IPI (defaults do produto)
    public int IdSituacaoPis { get; init; }
    public int IdSituacaoCofins { get; init; }
    public int IdSituacaoIpi { get; init; }
    public int IdModalidadeBcSt { get; init; }

    // Preços e margens
    public decimal PrecoCusto { get; init; }
    public decimal CustoMedio { get; init; }
    public decimal Margem { get; init; }
    public decimal MargemMinima { get; init; }
    public decimal MargemMaxima { get; init; }
    public decimal PrecoVenda { get; init; }
    public decimal PrecoMinimo { get; init; }
    public decimal PrecoMaximo { get; init; }

    // Estoque (limites; o saldo é movimento)
    public decimal EstoqueMinimo { get; init; }
    public decimal EstoqueMaximo { get; init; }
    public decimal EstoqueMedio { get; init; }

    // Impostos (defaults fiscais embutidos)
    public decimal IcmsAliquota { get; init; }
    public decimal IcmsIncidencia { get; init; }
    public decimal IpiAliquota { get; init; }
    public decimal IpiIncidencia { get; init; }
    public decimal MargemValorAgregado { get; init; }
    public decimal AliquotaIcmsSt { get; init; }
    public decimal PercentualReducaoSt { get; init; }
    public decimal ValorAgregado { get; init; }
    public decimal IncidenciaPis { get; init; }
    public decimal AliquotaPis { get; init; }
    public decimal IncidenciaCofins { get; init; }
    public decimal AliquotaCofins { get; init; }

    // Medidas / pesos
    public decimal QuantidadeEmbalagem { get; init; }
    public decimal QuantidadeVolume { get; init; }
    public decimal PesoBruto { get; init; }
    public decimal PesoLiquido { get; init; }
    public decimal Largura { get; init; }
    public decimal Altura { get; init; }
    public decimal Comprimento { get; init; }

    public bool EhProdutoAcabado { get; init; } = false;
    public bool EhMateriaPrima { get; init; } = false;

    /// <summary>idStatus de "Ativo" na rotina de Produtos (sge_select). Soft-delete usa <see cref="StatusInativo"/>.</summary>
    public const int StatusAtivo = 73;

    /// <summary>idStatus de "Inativo" — usado pela inativação (subDelete do legado).</summary>
    public const int StatusInativo = 74;
}
