using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Producao;

/// <summary>
/// Linha da lista de composições (BOM/receita do SGe). Init-props: o Dapper coage
/// smallint/contagens e o record posicional quebra na materialização.
/// </summary>
public sealed record ComposicaoListItem
{
    public int Id { get; init; }
    public int IdProduto { get; init; }
    public string CodigoProduto { get; init; } = "";
    public string Produto { get; init; } = "";
    public int QtdItens { get; init; }
}

/// <summary>
/// Item da composição (arq_composicaoitens, 1:N): uma matéria-prima e o peso que ela
/// contribui para o produto acabado. Campos de exibição (código/descrição/MP) são read-only.
/// </summary>
public sealed record ItemComposicao
{
    public int IdProduto { get; init; }
    public decimal Peso { get; init; }
    // Exibição (read-only, vêm do cad_produtos)
    public string CodigoProduto { get; init; } = "";
    public string Produto { get; init; } = "";
    public bool MateriaPrima { get; init; }
}

/// <summary>Detalhe da composição (header arq_composicao + itens) para a ficha.</summary>
public sealed record ComposicaoDetalhe
{
    public int Id { get; init; }
    public int IdProduto { get; init; }
    public string CodigoProduto { get; init; } = "";
    public string Produto { get; init; } = "";
    public IReadOnlyList<ItemComposicao> Itens { get; init; } = [];
}

/// <summary>Dados de gravação da composição (header + itens a regravar via DELETE+reinsert).</summary>
public sealed record ComposicaoGravacao
{
    /// <summary>Produto acabado (PA) cuja receita esta composição descreve.</summary>
    public int IdProduto { get; init; }
    public IReadOnlyList<ItemComposicao> Itens { get; init; } = [];
}

/// <summary>Critérios da lista de composições (busca por produto + sort + paginação).</summary>
public sealed record ComposicaoFiltro(
    string? Termo = null,
    string OrdenarPor = "produto",
    bool Descendente = false,
    int Pagina = 1,
    int Tamanho = 50);

public interface IComposicaoRepository
{
    Task<PagedResult<ComposicaoListItem>> ListarAsync(ComposicaoFiltro filtro, CancellationToken ct = default);
    Task<ComposicaoDetalhe?> ObterAsync(int id, CancellationToken ct = default);
    Task<int> CriarAsync(ComposicaoGravacao composicao, CancellationToken ct = default);
    Task<bool> AtualizarAsync(int id, ComposicaoGravacao composicao, CancellationToken ct = default);
    /// <summary>Exclui a composição e seus itens (hard delete — arq_composicao não tem status).</summary>
    Task<bool> ExcluirAsync(int id, CancellationToken ct = default);
    /// <summary>True se já existe outra composição para esse produto acabado (idExcluir ignora a própria).</summary>
    Task<bool> ProdutoJaTemComposicaoAsync(int idProduto, int? idExcluir = null, CancellationToken ct = default);
}
