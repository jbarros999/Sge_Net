using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Entradas;

/// <summary>Linha da lista de NF de Fornecedor (arq_entradas). Init-props.</summary>
public sealed record EntradaListItem
{
    public int Id { get; init; }
    public string Fornecedor { get; init; } = "";
    public decimal Docto { get; init; }
    public long Data { get; init; }
    public decimal TotalPedido { get; init; }
    public bool Confirmada { get; init; }
    public bool Ativa { get; init; }
    public string StatusDescricao { get; init; } = "";
}

/// <summary>Item de uma NF de Fornecedor (arq_entradasitens) — produto recebido + valores fiscais.</summary>
public sealed record ItemEntrada
{
    public int IdProduto { get; init; }
    public int IdUnidade { get; init; }
    public string DescrNotaFiscal { get; init; } = "";
    public decimal Quantidade { get; init; }
    public decimal PrecoUnitario { get; init; }
    public decimal Desconto { get; init; }
    public decimal TotalProduto { get; init; }
    public decimal IcmsAliquota { get; init; }
    public decimal IcmsBaseCalc { get; init; }
    public decimal IcmsValor { get; init; }
    // Exibição (read-only)
    public string CodigoProduto { get; init; } = "";
    public string Produto { get; init; } = "";
}

/// <summary>Parcela/vencimento da entrada (arq_entradasvenctos).</summary>
public sealed record VencimentoEntrada
{
    public int Parcela { get; init; }
    public string DataVencto { get; init; } = "";
    public decimal Valor { get; init; }
}

/// <summary>Detalhe da NF de Fornecedor (header + itens + vencimentos).</summary>
public sealed record EntradaDetalhe
{
    public int Id { get; init; }
    public int IdFornecedor { get; init; }
    public string Fornecedor { get; init; } = "";
    public int IdNatureza { get; init; }
    public int IdTransp { get; init; }
    public int IdFormaPagto { get; init; }
    public decimal Docto { get; init; }
    public string DataPedido { get; init; } = "";
    public string PrazoPagto { get; init; } = "";
    public decimal Frete { get; init; }
    public decimal Seguro { get; init; }
    public decimal Despesas { get; init; }
    public decimal Desconto { get; init; }
    public decimal IpiValor { get; init; }
    public decimal TotalProduto { get; init; }
    public decimal TotalPedido { get; init; }
    public string Observacao { get; init; } = "";
    public int IdStatus { get; init; }
    public bool Confirmada { get; init; }
    public IReadOnlyList<ItemEntrada> Itens { get; init; } = [];
    public IReadOnlyList<VencimentoEntrada> Vencimentos { get; init; } = [];
}

/// <summary>Dados de gravação da NF de Fornecedor.</summary>
public sealed record EntradaGravacao
{
    public int IdFornecedor { get; init; }
    public int IdNatureza { get; init; }
    public int IdTransp { get; init; }
    public int IdFormaPagto { get; init; }
    public decimal Docto { get; init; }
    public string DataPedido { get; init; } = "";
    public string PrazoPagto { get; init; } = "";
    public decimal Frete { get; init; }
    public decimal Seguro { get; init; }
    public decimal Despesas { get; init; }
    public decimal Desconto { get; init; }
    public decimal IpiValor { get; init; }
    public string Observacao { get; init; } = "";
    public IReadOnlyList<ItemEntrada> Itens { get; init; } = [];
    public IReadOnlyList<VencimentoEntrada> Vencimentos { get; init; } = [];

    /// <summary>Status (rotina genérica): 1 Ativo, 2 Inativo (cancelada). "Confirmada" = DataFaturamento &gt; 0.</summary>
    public const int StatusAtiva = 1;
    public const int StatusInativa = 2;
}

public sealed record EntradaFiltro(
    string? Termo = null, string OrdenarPor = "data", bool Descendente = true, int Pagina = 1, int Tamanho = 50);

public interface IEntradaRepository
{
    Task<PagedResult<EntradaListItem>> ListarAsync(EntradaFiltro filtro, CancellationToken ct = default);
    Task<EntradaDetalhe?> ObterAsync(int id, CancellationToken ct = default);
    Task<int> CriarAsync(EntradaGravacao entrada, CancellationToken ct = default);
    Task<bool> AtualizarAsync(int id, EntradaGravacao entrada, CancellationToken ct = default);
    /// <summary>Cancela (idStatus = 2) e, se já confirmada, estorna o estoque.</summary>
    Task<bool> CancelarAsync(int id, CancellationToken ct = default);
    /// <summary>
    /// Confirma a entrada (marca DataFaturamento) e dá ENTRADA no estoque: por item, recalcula o CUSTO MÉDIO
    /// (média ponderada do saldo×customédio antigo + qtde×preço), atualiza cad_produtos (QuantEstoque/PrecoCusto/
    /// CustoMedio) e grava a linha em arq_estoque. Idempotente (não confirma 2x). Fiel ao funGravaEstoque.
    /// </summary>
    Task<bool> ConfirmarAsync(int id, CancellationToken ct = default);
}
