namespace SGe.Net.Application.Producao;

/// <summary>Linha do resumo (agrupado por número de lote) — mestre da tela master-detail.</summary>
public sealed record LoteResumoItemDto(
    int LoteNumero, int QtdEntregas, decimal ValorTotal, long DataInicio, long DataFim, int QtdAbertos);

public sealed record LoteListItemDto(
    int Id, int LoteNumero, string Produtor, long DataRecto, long DataColheita,
    decimal ValorTotal, string StatusDescricao, bool Aberto);

/// <summary>Item do lote (quantidade/peso/valores/perdas + dados de exibição read-only).</summary>
public sealed record ItemLoteDto(
    int IdProduto, int IdUnidade, decimal QtdeRecebida, decimal PesoRecebido, decimal ValorUnitario,
    decimal ValorTotal, decimal QtdePerda, decimal PesoPerda,
    string CodigoProduto, string Produto, bool MateriaPrima);

/// <summary>Detalhe do lote (header + itens) devolvido à ficha.</summary>
public sealed record LoteDetalheDto(
    int Id, int IdCorrentista, string Produtor, int IdStatus, int LoteNumero,
    string DataRecto, string DataColheita, string DataBaixa, decimal ValorTotal, decimal ValorPerdas,
    string Observacao, IReadOnlyList<ItemLoteDto> Itens);

/// <summary>Entrada de item na gravação (exibição/MP é resolvida no GET).</summary>
public sealed record ItemLoteInputDto(
    int IdProduto, int IdUnidade, decimal QtdeRecebida, decimal PesoRecebido,
    decimal ValorUnitario, decimal ValorTotal, decimal QtdePerda, decimal PesoPerda);

/// <summary>Entrada de criação/edição do lote.</summary>
public sealed record LoteInputDto(
    int IdCorrentista, int LoteNumero, string DataRecto, string DataColheita,
    decimal ValorPerdas, string? Observacao, IReadOnlyList<ItemLoteInputDto>? Itens);
