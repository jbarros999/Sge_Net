namespace SGe.Net.Application.Pedidos;

public sealed record PedidoListItemDto(
    int Id, long DataPedido, int IdCorrentista, string CorrentistaNome, decimal TotalPedido, string StatusDescricao, bool Cancelado);

/// <summary>Item devolvido (com fiscal calculado).</summary>
public sealed record ItemPedidoDto(
    int IdProduto, string Codigo, string Descricao, string Unidade, int IdUnidade, int IdSitTrib,
    decimal Quantidade, decimal PrecoUnitario, decimal Desconto, decimal TotalProduto,
    decimal IcmsBase, decimal IcmsValor, decimal IcmsBaseSt, decimal IcmsValorSt,
    decimal IpiValor, decimal PisValor, decimal CofinsValor, string Cfop = "");

public sealed record VencimentoDto(int Parcela, long DataVencto, decimal Valor);

public sealed record PedidoDto(
    int Id, string Tipo, int IdStatus, string StatusDescricao, int IdCorrentista, string CorrentistaNome,
    int IdVendedor, int IdTransportador, int IdNatureza1, int IdNatureza2, int IdFormaPagto, int IdFormulaPagto, string PrazoPagto,
    decimal Frete, decimal Seguro, decimal Despesas, decimal Desconto, string Observacao, long DataPedido,
    decimal TotalProduto, decimal TotalPedido, decimal IcmsBase, decimal IcmsValor, decimal IcmsIsento,
    decimal IcmsOutros, decimal IcmsBaseSt, decimal IcmsValorSt, decimal IpiBase, decimal IpiValor, decimal InssValor,
    decimal PisBase, decimal PisValor, decimal CofinsBase, decimal CofinsValor,
    IReadOnlyList<ItemPedidoDto> Itens, IReadOnlyList<VencimentoDto> Vencimentos);

/// <summary>Item de entrada — só o essencial; o fiscal é prefillado do produto no servidor.</summary>
public sealed record ItemPedidoInputDto(int IdProduto, decimal Quantidade, decimal PrecoUnitario, decimal Desconto);

/// <summary>Requisição de confirmação em lote (ids marcados na lista).</summary>
public sealed record ConfirmarLoteRequest(IReadOnlyList<int> Ids);

/// <summary>Resultado da confirmação de um pedido no lote.</summary>
public sealed record ResultadoLoteDto(int Id, bool Ok, IReadOnlyList<string> Erros);

/// <summary>Entrada do pedido (cabeçalho + itens + vencimentos). Tipo: "saida" | "entrada".</summary>
public sealed record PedidoInputDto(
    string Tipo, int IdCorrentista, int IdVendedor, int IdTransportador, int IdNatureza1, int IdFormaPagto,
    int IdFormulaPagto, string? PrazoPagto, decimal Frete, decimal Seguro, decimal Despesas, decimal Desconto,
    string? Observacao, IReadOnlyList<ItemPedidoInputDto>? Itens, IReadOnlyList<VencimentoDto>? Vencimentos,
    int IdNatureza2 = 0);
