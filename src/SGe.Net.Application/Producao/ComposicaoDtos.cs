namespace SGe.Net.Application.Producao;

public sealed record ComposicaoListItemDto(
    int Id, int IdProduto, string CodigoProduto, string Produto, int QtdItens);

/// <summary>Item da composição (peso da MP + dados de exibição read-only).</summary>
public sealed record ItemComposicaoDto(
    int IdProduto, decimal Peso, string CodigoProduto, string Produto, bool MateriaPrima);

/// <summary>Detalhe da composição (header + itens) devolvido à ficha.</summary>
public sealed record ComposicaoDetalheDto(
    int Id, int IdProduto, string CodigoProduto, string Produto, IReadOnlyList<ItemComposicaoDto> Itens);

/// <summary>Entrada de item na gravação (só idProduto + peso; exibição é resolvida no GET).</summary>
public sealed record ItemComposicaoInputDto(int IdProduto, decimal Peso);

/// <summary>Entrada de criação/edição da composição.</summary>
public sealed record ComposicaoInputDto(int IdProduto, IReadOnlyList<ItemComposicaoInputDto>? Itens);
