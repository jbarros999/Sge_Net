using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Produtos;

/// <summary>Critérios de consulta da lista de produtos (objLista: filtro + sort + paginação).</summary>
/// <param name="Termo">Busca incremental por CÓDIGO ou DESCRIÇÃO (LIKE). Null/vazio = todos.</param>
/// <param name="OrdenarPor">Campo de ordenação (whitelist): codigo, descricao, precoVenda, estoque.</param>
/// <param name="Descendente">Ordem decrescente.</param>
/// <param name="Pagina">Página (1-based).</param>
/// <param name="Tamanho">Itens por página.</param>
public sealed record ProdutoFiltro(
    string? Termo = null,
    string OrdenarPor = "descricao",
    bool Descendente = false,
    int Pagina = 1,
    int Tamanho = 50);

/// <summary>Defaults fiscais do produto p/ prefill do item de pedido (cad_produtos). Init-props (Dapper).</summary>
public sealed record ProdutoFiscal
{
    public int Id { get; init; }
    public string Codigo { get; init; } = "";
    public string Descricao { get; init; } = "";
    public int IdUnidade { get; init; }
    public string Unidade { get; init; } = "";
    public decimal PrecoVenda { get; init; }
    public int IdSitTrib { get; init; }
    public decimal IcmsAliquota { get; init; }
    public decimal IcmsIncidencia { get; init; }
    public decimal Iva { get; init; }
    public int IdSitIpi { get; init; }
    public decimal IpiAliquota { get; init; }
    public decimal IpiIncidencia { get; init; }
    public int IdSitPis { get; init; }
    public decimal PisIncidencia { get; init; }
    public decimal PisAliquota { get; init; }
    public int IdSitCofins { get; init; }
    public decimal CofinsIncidencia { get; init; }
    public decimal CofinsAliquota { get; init; }
}

/// <summary>Porta (Domain) de acesso a <c>cad_produtos</c>. Implementada na Infrastructure (Dapper).</summary>
public interface IProdutoRepository
{
    Task<PagedResult<Produto>> ListarAsync(ProdutoFiltro filtro, CancellationToken ct = default);
    Task<Produto?> ObterPorIdAsync(int id, CancellationToken ct = default);

    /// <summary>Defaults fiscais do produto (ICMS/IPI/PIS/COFINS/IVA/sit. trib.) p/ prefill do item.</summary>
    Task<ProdutoFiscal?> ObterFiscalAsync(int id, CancellationToken ct = default);

    /// <summary>
    /// Cria o produto e seus efeitos colaterais numa transação (paridade com o funSave):
    /// grava <c>cad_produtos</c> (código = id quando vazio), lança o estoque inicial em
    /// <c>arq_estoque</c> e inclui o produto em todas as tabelas de preço. Retorna o novo idProduto.
    /// </summary>
    Task<int> CriarAsync(ProdutoGravacao produto, CancellationToken ct = default);

    /// <summary>Atualiza as colunas editáveis de <c>cad_produtos</c>. Retorna false se o id não existe.</summary>
    Task<bool> AtualizarAsync(int id, ProdutoGravacao produto, CancellationToken ct = default);

    /// <summary>Inativação (soft-delete do SGe): marca idStatus = Inativo. Retorna false se o id não existe.</summary>
    Task<bool> InativarAsync(int id, CancellationToken ct = default);
}
