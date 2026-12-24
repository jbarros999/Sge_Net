namespace SGe.Net.Application.Precos;

public sealed record TabelaPrecoListItemDto(
    int Id, string Codigo, string Descricao, decimal MargemVenda, int QtdItens, string StatusDescricao, bool Ativo);

public sealed record ItemPrecoDto(
    int IdProduto, decimal PrecoVenda, decimal PrecoMinimo, decimal PrecoMaximo, decimal CustoMedio,
    string CodigoProduto, string Produto);

public sealed record TabelaPrecoDetalheDto(
    int Id, string Codigo, string Descricao, int IdCategoria, decimal MargemVenda, decimal MargemMinima,
    decimal MargemMaxima, int IdStatus, IReadOnlyList<ItemPrecoDto> Itens);

public sealed record ItemPrecoInputDto(
    int IdProduto, decimal PrecoVenda, decimal PrecoMinimo, decimal PrecoMaximo, decimal CustoMedio);

public sealed record TabelaPrecoInputDto(
    string Codigo, string Descricao, int IdCategoria, decimal MargemVenda, decimal MargemMinima,
    decimal MargemMaxima, IReadOnlyList<ItemPrecoInputDto>? Itens);
