using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Producao;

/// <summary>
/// Linha do RESUMO da lista, agrupada por número de lote (paridade com o "Comprovante Sumarizado"
/// do legado, clsplotesumarizado). Um número agrupa N entregas (registros arq_loterecto).
/// </summary>
public sealed record LoteResumoItem
{
    public int LoteNumero { get; init; }
    public int QtdEntregas { get; init; }
    public decimal ValorTotal { get; init; }
    public long DataInicio { get; init; }
    public long DataFim { get; init; }
    public int QtdAbertos { get; init; }
}

/// <summary>
/// Linha da lista de lotes de recebimento (arq_loterecto). Init-props: o Dapper coage
/// tipos numéricos e o record posicional quebra na materialização.
/// </summary>
public sealed record LoteListItem
{
    public int Id { get; init; }
    public int LoteNumero { get; init; }
    public string Produtor { get; init; } = "";
    public long DataRecto { get; init; }
    public long DataColheita { get; init; }
    public decimal ValorTotal { get; init; }
    public string StatusDescricao { get; init; } = "";
    public bool Aberto { get; init; }
}

/// <summary>
/// Item do lote (arq_loterectoitens, 1:N): matéria-prima recebida com quantidade/peso/valores e perdas.
/// QtdeProducao/QtdeSaida começam zeradas (são consumidas depois pela Baixa de Produção).
/// Campos de exibição (código/descrição/MP) são read-only.
/// </summary>
public sealed record ItemLote
{
    public int IdProduto { get; init; }
    public int IdUnidade { get; init; }
    public decimal QtdeRecebida { get; init; }
    public decimal PesoRecebido { get; init; }
    public decimal ValorUnitario { get; init; }
    public decimal ValorTotal { get; init; }
    public decimal QtdePerda { get; init; }
    public decimal PesoPerda { get; init; }
    // Exibição (read-only, vêm do cad_produtos)
    public string CodigoProduto { get; init; } = "";
    public string Produto { get; init; } = "";
    public bool MateriaPrima { get; init; }
}

/// <summary>Detalhe do lote (header arq_loterecto + itens) para a ficha.</summary>
public sealed record LoteDetalhe
{
    public int Id { get; init; }
    public int IdCorrentista { get; init; }
    public string Produtor { get; init; } = "";
    public int IdStatus { get; init; }
    public int LoteNumero { get; init; }
    public string DataRecto { get; init; } = "";
    public string DataColheita { get; init; } = "";
    public string DataBaixa { get; init; } = "";
    public decimal ValorTotal { get; init; }
    public decimal ValorPerdas { get; init; }
    public string Observacao { get; init; } = "";
    public IReadOnlyList<ItemLote> Itens { get; init; } = [];
}

/// <summary>Dados de gravação do lote (header + itens a regravar via DELETE+reinsert).</summary>
public sealed record LoteGravacao
{
    public int IdCorrentista { get; init; }
    public int LoteNumero { get; init; }
    public string DataRecto { get; init; } = "";
    public string DataColheita { get; init; } = "";
    public decimal ValorPerdas { get; init; }
    public string Observacao { get; init; } = "";
    public IReadOnlyList<ItemLote> Itens { get; init; } = [];

    /// <summary>Status (faixa da rotina 124, reusada pelos Lotes — quirk do legado):
    /// 220 Aberto (lote de MP disponível p/ produção), 221 Baixado, 222 Cancelado.</summary>
    public const int StatusAberto = 220;
    public const int StatusBaixado = 221;
    public const int StatusCancelado = 222;
}

/// <summary>Critérios da lista de lotes (busca + sort + paginação; LoteNumero filtra as entregas de um número).</summary>
public sealed record LoteFiltro(
    string? Termo = null,
    string OrdenarPor = "data",
    bool Descendente = true,
    int Pagina = 1,
    int Tamanho = 50,
    int? LoteNumero = null);

public interface ILoteRepository
{
    /// <summary>Resumo agrupado por número de lote (mestre da tela). Um número agrupa N entregas.</summary>
    Task<PagedResult<LoteResumoItem>> ListarResumoAsync(LoteFiltro filtro, CancellationToken ct = default);
    /// <summary>Entregas (registros arq_loterecto) — detalhe; use filtro.LoteNumero p/ as de um número.</summary>
    Task<PagedResult<LoteListItem>> ListarAsync(LoteFiltro filtro, CancellationToken ct = default);
    Task<LoteDetalhe?> ObterAsync(int id, CancellationToken ct = default);
    Task<int> CriarAsync(LoteGravacao lote, CancellationToken ct = default);
    Task<bool> AtualizarAsync(int id, LoteGravacao lote, CancellationToken ct = default);
    /// <summary>Cancela o lote (idStatus = 222). False se o id não existe.</summary>
    Task<bool> CancelarAsync(int id, CancellationToken ct = default);
}
