using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Precos;

/// <summary>Linha da lista de tabelas de preço (tab_tabprecos). Init-props.</summary>
public sealed record TabelaPrecoListItem
{
    public int Id { get; init; }
    public string Codigo { get; init; } = "";
    public string Descricao { get; init; } = "";
    public decimal MargemVenda { get; init; }
    public int QtdItens { get; init; }
    public string StatusDescricao { get; init; } = "";
    public bool Ativo { get; init; }
}

/// <summary>Item de preço (tab_tabprecositens): preço de um produto na tabela. Preço = Custo × (1 + margem/100).</summary>
public sealed record ItemPreco
{
    public int IdProduto { get; init; }
    public decimal PrecoVenda { get; init; }
    public decimal PrecoMinimo { get; init; }
    public decimal PrecoMaximo { get; init; }
    public decimal CustoMedio { get; init; }
    // Exibição (read-only)
    public string CodigoProduto { get; init; } = "";
    public string Produto { get; init; } = "";
}

/// <summary>Detalhe da tabela de preço (cabeçalho + itens).</summary>
public sealed record TabelaPrecoDetalhe
{
    public int Id { get; init; }
    public string Codigo { get; init; } = "";
    public string Descricao { get; init; } = "";
    public int IdCategoria { get; init; }
    public decimal MargemVenda { get; init; }
    public decimal MargemMinima { get; init; }
    public decimal MargemMaxima { get; init; }
    public int IdStatus { get; init; }
    public IReadOnlyList<ItemPreco> Itens { get; init; } = [];
}

/// <summary>Dados de gravação (cabeçalho + itens a regravar via DELETE+reinsert).</summary>
public sealed record TabelaPrecoGravacao
{
    public string Codigo { get; init; } = "";
    public string Descricao { get; init; } = "";
    public int IdCategoria { get; init; }
    public decimal MargemVenda { get; init; }
    public decimal MargemMinima { get; init; }
    public decimal MargemMaxima { get; init; }
    public IReadOnlyList<ItemPreco> Itens { get; init; } = [];

    /// <summary>Status da rotina Tabela de Preço (79): 71 Ativo, 72 Inativo (soft-delete).</summary>
    public const int StatusAtivo = 71;
    public const int StatusInativo = 72;
}

public sealed record TabelaPrecoFiltro(
    string? Termo = null, string OrdenarPor = "descricao", bool Descendente = false, int Pagina = 1, int Tamanho = 50);

public interface ITabelaPrecoRepository
{
    Task<PagedResult<TabelaPrecoListItem>> ListarAsync(TabelaPrecoFiltro filtro, CancellationToken ct = default);
    Task<TabelaPrecoDetalhe?> ObterAsync(int id, CancellationToken ct = default);
    Task<int> CriarAsync(TabelaPrecoGravacao tabela, CancellationToken ct = default);
    Task<bool> AtualizarAsync(int id, TabelaPrecoGravacao tabela, CancellationToken ct = default);
    Task<bool> InativarAsync(int id, CancellationToken ct = default);
    Task<bool> CodigoExisteAsync(string codigo, int? idExcluir = null, CancellationToken ct = default);
    /// <summary>Preço de venda do produto na tabela do correntista (cad_clientes.idTabPreco);
    /// fallback no PrecoVenda base do produto. Usado pelo Pedido.</summary>
    Task<decimal> PrecoParaCorrentistaAsync(int idProduto, int idCorrentista, CancellationToken ct = default);
    /// <summary>Produtos de uma categoria como itens de preço (CustoMedio/PrecoVenda do produto) — base da ficha.</summary>
    Task<IReadOnlyList<ItemPreco>> ProdutosDaCategoriaAsync(int idCategoria, CancellationToken ct = default);
}
