namespace SGe.Net.Application.Producao;

public sealed record ProducaoListItemDto(
    int Id, string CodigoProduto, string Produto, decimal QuantPedida, decimal QuantBaixa,
    long Data, string StatusDescricao, bool Produzido);

/// <summary>Lote candidato ao consumo (composição × MP × lotes abertos).</summary>
public sealed record LoteCandidatoDto(
    int IdLoteRecto, int LoteNumero, long DataColheita, int IdProduto, string CodigoProduto, string Produto,
    string Produtor, int IdUnidade, decimal PesoLote, decimal SaldoUnidades, decimal DisponivelKg, decimal PesoItem);

/// <summary>Item consumido na produção (no GET, com dados de exibição).</summary>
public sealed record ItemProducaoDto(
    int IdLoteRecto, int IdProduto, int IdUnidade, decimal QuantDisponivel, decimal QuantProduzida,
    int LoteNumero, string Produto, string Produtor);

public sealed record ProducaoDetalheDto(
    int Id, int IdProduto, string CodigoProduto, string Produto, int IdStatus, decimal QuantPedida,
    decimal QuantBaixa, string DataCadastro, string DataBaixa, string Observacao, IReadOnlyList<ItemProducaoDto> Itens);

/// <summary>Item a consumir na gravação (kg em QuantProduzida; PesoLote p/ converter → unidades do lote).</summary>
public sealed record ItemProducaoInputDto(
    int IdLoteRecto, int IdProduto, int IdUnidade, decimal QuantDisponivel, decimal QuantProduzida,
    decimal PesoLote, decimal QtdePerda);

/// <summary>Entrada da baixa de produção.</summary>
public sealed record ProducaoInputDto(
    int IdProduto, decimal QuantPedida, decimal QuantBaixa, string? Observacao, IReadOnlyList<ItemProducaoInputDto>? Itens);
