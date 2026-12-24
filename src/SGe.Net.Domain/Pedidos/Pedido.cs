using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Pedidos;

/// <summary>Tipo do pedido — determina a rotina/status (Saída=17, Entrada=53) e a direção fiscal.</summary>
public enum TipoPedido { Saida, Entrada }

/// <summary>Linha da lista de pedidos.</summary>
public sealed record PedidoListItem
{
    public int Id { get; init; }
    public long DataPedido { get; init; }
    public int IdCorrentista { get; init; }
    public string CorrentistaNome { get; init; } = "";
    public decimal TotalPedido { get; init; }
    public string StatusDescricao { get; init; } = "";
    public bool Cancelado { get; init; }
}

/// <summary>
/// Item do pedido (≈ ItemNotaFiscal + PIS/COFINS). Carrega os parâmetros fiscais (vindos do produto)
/// e os resultados calculados pelo motor fiscal. Init-props (Dapper coage float→decimal).
/// </summary>
public sealed record ItemPedido
{
    public int Id { get; init; }
    public int IdProduto { get; init; }
    public int IdUnidade { get; init; }
    public int IdSitTrib { get; init; }
    public int IdNatureza { get; init; }
    /// <summary>CFOP resolvido do item (da natureza do item) — exibido no grid (read-only).</summary>
    public string Cfop { get; init; } = "";
    public string Codigo { get; init; } = "";
    public string Descricao { get; init; } = "";
    public string Unidade { get; init; } = "";

    public decimal Quantidade { get; init; }
    public decimal PrecoUnitario { get; init; }
    public decimal Desconto { get; init; }
    public decimal TotalProduto { get; init; }

    // Parâmetros fiscais (percentuais), normalmente prefillados do produto.
    public decimal IcmsAliquota { get; init; }
    public decimal IcmsIncidencia { get; init; }
    public decimal Iva { get; init; }
    public decimal IpiAliquota { get; init; }
    public decimal IpiIncidencia { get; init; }
    public int IdSitPis { get; init; }
    public decimal PisIncidencia { get; init; }
    public decimal PisAliquota { get; init; }
    public int IdSitCofins { get; init; }
    public decimal CofinsIncidencia { get; init; }
    public decimal CofinsAliquota { get; init; }
    public int IdSitIpi { get; init; }

    // Resultados (preenchidos pelo motor fiscal).
    public decimal IcmsBase { get; init; }
    public decimal IcmsValor { get; init; }
    public decimal IcmsBaseSt { get; init; }
    public decimal IcmsValorSt { get; init; }
    public decimal IpiBase { get; init; }
    public decimal IpiValor { get; init; }
    public decimal PisBase { get; init; }
    public decimal PisValor { get; init; }
    public decimal CofinsBase { get; init; }
    public decimal CofinsValor { get; init; }
}

/// <summary>Vencimento/parcela do pedido (arq_pedidosvenctos) — plano de pagamento.</summary>
public sealed record Vencimento
{
    public int Parcela { get; init; }
    public long DataVencto { get; init; }
    public decimal Valor { get; init; }
}

/// <summary>Pedido (cabeçalho + itens + vencimentos + totais fiscais). Saída ou Entrada.</summary>
public sealed record Pedido
{
    public int Id { get; init; }
    public int IdEmpresa { get; init; }
    public TipoPedido Tipo { get; init; }
    public int IdStatus { get; init; }
    public string StatusDescricao { get; init; } = "";
    public int IdCorrentista { get; init; }
    public string CorrentistaNome { get; init; } = "";
    public int IdVendedor { get; init; }
    public int IdTransportador { get; init; }
    public int IdNatureza1 { get; init; }
    /// <summary>2ª natureza de operação (CFOP2) — opcional, no cabeçalho (fiel ao legado). 0 = não usa.</summary>
    public int IdNatureza2 { get; init; }
    public int IdFormaPagto { get; init; }
    public int IdFormulaPagto { get; init; }
    public string PrazoPagto { get; init; } = "";
    public decimal Frete { get; init; }
    public decimal Seguro { get; init; }
    public decimal Despesas { get; init; }
    public decimal Desconto { get; init; }
    public string Observacao { get; init; } = "";
    public long DataPedido { get; init; }
    /// <summary>Categoria do correntista (usada no INSS produtor em entradas) — preenchida na leitura.</summary>
    public string CategoriaCorrentista { get; init; } = "";

    // Totais (preenchidos pelo motor fiscal).
    public decimal TotalProduto { get; init; }
    public decimal TotalPedido { get; init; }
    public decimal IcmsBase { get; init; }
    public decimal IcmsValor { get; init; }
    public decimal IcmsIsento { get; init; }
    public decimal IcmsOutros { get; init; }
    public decimal IcmsBaseSt { get; init; }
    public decimal IcmsValorSt { get; init; }
    public decimal IpiBase { get; init; }
    public decimal IpiValor { get; init; }
    public decimal InssValor { get; init; }
    public decimal PisBase { get; init; }
    public decimal PisValor { get; init; }
    public decimal CofinsBase { get; init; }
    public decimal CofinsValor { get; init; }

    public IReadOnlyList<ItemPedido> Itens { get; init; } = [];
    public IReadOnlyList<Vencimento> Vencimentos { get; init; } = [];

    // Status por rotina (cad_status): Saída rotina 17, Entrada rotina 53.
    public const int StatusSaidaAberto = 62;
    public const int StatusSaidaConfirmado = 63;
    public const int StatusSaidaCancelado = 65;
    /// <summary>Faturado (saída) — 64 e a duplicata 68 do cad_status. Pedido faturado não pode ser cancelado.</summary>
    public const int StatusSaidaFaturado = 64;
    public const int StatusSaidaFaturado2 = 68;
    public const int StatusEntradaAberto = 111;
    public const int StatusEntradaConfirmado = 112;
    public const int StatusEntradaCancelado = 114;
    public const int RotinaSaida = 17;
    public const int RotinaEntrada = 53;

    public static int StatusAberto(TipoPedido t) => t == TipoPedido.Entrada ? StatusEntradaAberto : StatusSaidaAberto;
    public static int StatusConfirmado(TipoPedido t) => t == TipoPedido.Entrada ? StatusEntradaConfirmado : StatusSaidaConfirmado;
    public static int StatusCancelado(TipoPedido t) => t == TipoPedido.Entrada ? StatusEntradaCancelado : StatusSaidaCancelado;
    public static int Rotina(TipoPedido t) => t == TipoPedido.Entrada ? RotinaEntrada : RotinaSaida;

    /// <summary>Transação contábil padrão do pedido (legado clsPedido:7876+): Saída=9 / Entrada=183.
    /// Fallback quando a natureza1 não define IDTRANSCONTABIL.</summary>
    public const int TransContabilSaida = 9;
    public const int TransContabilEntrada = 183;
    public static int TransContabilPadrao(TipoPedido t) => t == TipoPedido.Entrada ? TransContabilEntrada : TransContabilSaida;
    /// <summary>True se o status é Faturado (saída 64/68) — bloqueia o cancelamento.</summary>
    public static bool EhFaturado(int idStatus) => idStatus is StatusSaidaFaturado or StatusSaidaFaturado2;
}

/// <summary>Critérios da lista de pedidos (filtra por tipo via rotina do status).</summary>
/// <param name="Filtros">Filtro por coluna (chave→texto), estilo FilterBar: cada um vira AND expr LIKE.</param>
public sealed record PedidoFiltro(
    TipoPedido Tipo,
    string? Termo = null,
    string OrdenarPor = "data",
    bool Descendente = true,
    int Pagina = 1,
    int Tamanho = 50,
    IReadOnlyDictionary<string, string>? Filtros = null);

public interface IPedidoRepository
{
    Task<PagedResult<PedidoListItem>> ListarAsync(PedidoFiltro filtro, CancellationToken ct = default);
    Task<Pedido?> ObterAsync(int id, CancellationToken ct = default);
    Task<int> CriarAsync(Pedido pedido, CancellationToken ct = default);
    Task<bool> AtualizarAsync(int id, Pedido pedido, CancellationToken ct = default);
    /// <summary>Cancela (idStatus = cancelado da rotina do pedido). False se não existe.</summary>
    Task<bool> CancelarAsync(int id, CancellationToken ct = default);

    /// <summary>Define o status do pedido (ex.: Confirmado). False se não existe.</summary>
    Task<bool> DefinirStatusAsync(int id, int idStatus, CancellationToken ct = default);

    /// <summary>Flags da natureza de operação (cad_naturezas): gera receber/pagar e movimenta estoque?</summary>
    Task<(bool CReceber, bool CPagar, bool Estoque)> FlagsNaturezaAsync(int idNatureza, CancellationToken ct = default);
    /// <summary>CFOP de uma natureza (cad_naturezas.CFOP). Vazio se a natureza não existe.</summary>
    Task<string> CfopNaturezaAsync(int idNatureza, CancellationToken ct = default);
    /// <summary>Código da fórmula de pagamento (tab_formulapagto.Codigo): DD/FS/FD/FQ/FM — dirige o cálculo
    /// dos vencimentos (funCalcVenctos). Vazio = tratado como DD (dias corridos).</summary>
    Task<string> CodigoFormulaPagtoAsync(int idFormulaPagto, CancellationToken ct = default);

    /// <summary>Descrição da categoria do correntista (cad_categorias) — usada na regra do INSS produtor
    /// rural na entrada. Vazio se não tiver categoria.</summary>
    Task<string> ObterCategoriaCorrentistaAsync(int idCorrentista, CancellationToken ct = default);
}
