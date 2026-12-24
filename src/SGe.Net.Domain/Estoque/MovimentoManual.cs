namespace SGe.Net.Domain.Estoque;

/// <summary>Operação de movimento manual de estoque (rotina 29). Fiel ao legado clsEstoque.</summary>
public enum OperacaoEstoque
{
    Entrada,
    Saida,
    Quebra,
}

/// <summary>
/// Movimento manual de estoque (tela rotina 29) — entrada/saída/quebra avulsa, com justificativa.
/// idNatureza fixa = 525 "CORREÇÃO DE ESTOQUE" (fiel ao clsEstoque.funGravaEstoque:1189).
/// </summary>
public sealed record MovimentoManualEstoque
{
    public int IdProduto { get; init; }
    public OperacaoEstoque Operacao { get; init; }
    public decimal Quantidade { get; init; }
    /// <summary>Custo médio informado (correção). Se &gt; 0 e operação Entrada, atualiza o custo do produto.</summary>
    public decimal? CustoMedio { get; init; }
    public string Documento { get; init; } = "";
    public string Justificativa { get; init; } = "";

    /// <summary>Natureza fixa do movimento manual (cad_naturezas 525 "Correção de Estoque").</summary>
    public const int NaturezaCorrecao = 525;
}

/// <summary>Saldo corrente de um produto (p/ a tela de movimento mostrar antes de gravar).</summary>
public sealed record SaldoProduto
{
    public int IdProduto { get; init; }
    public string Codigo { get; init; } = "";
    public string Descricao { get; init; } = "";
    public int IdUnidade { get; init; }
    public string Unidade { get; init; } = "";
    public decimal QuantEstoque { get; init; }
    public decimal CustoMedio { get; init; }
}

/// <summary>Linha do extrato (razonete) de movimentos de um produto em arq_estoque.</summary>
public sealed record MovimentoEstoqueItem
{
    public long Data { get; init; }
    public string Documento { get; init; } = "";
    public decimal Entrada { get; init; }
    public decimal Saida { get; init; }
    public decimal SaldoAtual { get; init; }
    public decimal CustoMedio { get; init; }
    public string Justificativa { get; init; } = "";
}
