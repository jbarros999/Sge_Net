using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Cheques;

/// <summary>Linha da lista de cheques (arq_cheques). Init-props.</summary>
public sealed record ChequeListItem
{
    public int Id { get; init; }
    public int IdStatus { get; init; }
    public bool TemBaixaContabil { get; init; }
    public string PedidoOrigem { get; init; } = "";
    public string NumeroCheque { get; init; } = "";
    public string Banco { get; init; } = "";
    public string Emitente { get; init; } = "";
    public decimal Valor { get; init; }
    public long DataVencimento { get; init; }
    public string StatusDescricao { get; init; } = "";
}

/// <summary>Detalhe/gravação de um cheque (controle por status: lifecycle rotina 75). Datas em yyyy-MM-dd (epoch no banco).</summary>
public sealed record ChequeDetalhe
{
    public int Id { get; init; }
    public int IdBanco { get; init; }
    public int IdCorrentista { get; init; }
    public int IdStatus { get; init; }
    public int IdPedido { get; init; }
    public string TipoPedido { get; init; } = "";
    public string PedidoOrigem { get; init; } = "";
    public string NumeroCheque { get; init; } = "";
    public string Agencia { get; init; } = "";
    public string Conta { get; init; } = "";
    public string Emitente { get; init; } = "";
    public decimal Valor { get; init; }
    public string DataEmissao { get; init; } = "";
    public string DataVencimento { get; init; } = "";
    public string DataBomPara { get; init; } = "";
    public string DataDeposito { get; init; } = "";
    public string DataCompensacao { get; init; } = "";
    public string DataDevolucao { get; init; } = "";
    public string Observacao { get; init; } = "";

    /// <summary>Status (rotina 75): 14 Pendente, 11 Depósito, 13 Descontado, 12 Reapresentação, 15 Devolvido, 16 Incobrável, 17 Temporário.</summary>
    public const int StatusPendente = 14;
    public const int StatusDescontado = 13;
}

public sealed record ChequeFiltro(
    string? Termo = null, int? IdStatus = null, string OrdenarPor = "vencimento", bool Descendente = true, int Pagina = 1, int Tamanho = 50);

public sealed record ChequeLiquidacaoInput(IReadOnlyList<int> Ids, long DataCompensacao, int IdStatusLiquidado);
public sealed record ChequeLiquidacaoFalha(int Id, string Erro);

public interface IChequeRepository
{
    Task<PagedResult<ChequeListItem>> ListarAsync(ChequeFiltro filtro, CancellationToken ct = default);
    Task<ChequeDetalhe?> ObterAsync(int id, CancellationToken ct = default);
    Task<int> ObterStatusLiquidadoIdAsync(CancellationToken ct = default);
    Task<int> CriarAsync(ChequeDetalhe cheque, CancellationToken ct = default);
    Task<bool> AtualizarAsync(int id, ChequeDetalhe cheque, CancellationToken ct = default);
    Task<IReadOnlyList<ChequeLiquidacaoFalha>> LiquidarLoteAsync(ChequeLiquidacaoInput liquidacao, CancellationToken ct = default);
}
