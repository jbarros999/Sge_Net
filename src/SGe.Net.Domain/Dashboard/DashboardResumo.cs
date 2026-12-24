namespace SGe.Net.Domain.Dashboard;

/// <summary>Resumo de Contas a Receber/Pagar em aberto, em janelas de vencimento (epoch).</summary>
public sealed record ContasResumo
{
    public decimal VencidoValor { get; init; }
    public int VencidoQtd { get; init; }
    public decimal HojeValor { get; init; }
    public int HojeQtd { get; init; }
    public decimal Prox7Valor { get; init; }
    public int Prox7Qtd { get; init; }
    public decimal Prox30Valor { get; init; }
    public int Prox30Qtd { get; init; }
    public decimal AbertoTotal { get; init; }
    public int AbertoQtd { get; init; }
}

/// <summary>Cheques pendentes (a compensar) e suas janelas de vencimento.</summary>
public sealed record ChequesResumo
{
    public int PendentesQtd { get; init; }
    public decimal PendentesValor { get; init; }
    public int VencidosQtd { get; init; }
    public decimal VencidosValor { get; init; }
    public int Prox30Qtd { get; init; }
    public decimal Prox30Valor { get; init; }
}

/// <summary>Produto em situação crítica de estoque (negativo ou abaixo do mínimo).</summary>
public sealed record EstoqueCriticoItem
{
    public string Codigo { get; init; } = "";
    public string Descricao { get; init; } = "";
    public decimal Saldo { get; init; }
    public decimal Minimo { get; init; }
}

/// <summary>Posição de estoque: críticos + valor total da posição.</summary>
public sealed record EstoqueResumo
{
    public int Zerados { get; init; }
    public int AbaixoMinimo { get; init; }
    public int Negativos { get; init; }
    public decimal ValorPosicao { get; init; }
    public IReadOnlyList<EstoqueCriticoItem> Itens { get; init; } = [];
}

/// <summary>Vendas (pedidos de saída) e produção (lotes) do mês de referência.</summary>
public sealed record VendasResumo
{
    public int AbertosQtd { get; init; }
    public decimal AbertosValor { get; init; }
    public int FaturadosMesQtd { get; init; }
    public decimal FaturadosMesValor { get; init; }
    public int PedidosMesQtd { get; init; }
    public int LotesMesQtd { get; init; }
    public decimal LotesMesValor { get; init; }
    public int LotesAbertosQtd { get; init; }
}

/// <summary>
/// Agregado da Área de Trabalho (home). Tela nova — não existia no legado. Blocos são NULOS quando o
/// usuário não tem permissão na área correspondente (o bloco nem é calculado — não vaza no JSON).
/// </summary>
public sealed record DashboardResumo
{
    public string MesReferencia { get; init; } = "";
    public ContasResumo? Receber { get; init; }
    public ContasResumo? Pagar { get; init; }
    public ChequesResumo? Cheques { get; init; }
    public EstoqueResumo? Estoque { get; init; }
    public VendasResumo? Vendas { get; init; }
}

/// <summary>Quais blocos calcular (= permissão do usuário por área). Admin libera todos.</summary>
public sealed record DashboardFiltro(bool Receber, bool Pagar, bool Cheques, bool Estoque, bool Vendas);

public interface IDashboardRepository
{
    Task<DashboardResumo> ObterResumoAsync(DashboardFiltro filtro, CancellationToken ct = default);
}
