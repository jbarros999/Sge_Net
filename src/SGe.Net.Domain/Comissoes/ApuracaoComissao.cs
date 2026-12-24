namespace SGe.Net.Domain.Comissoes;

/// <summary>
/// Linha da apuração de comissões (NOVO — o legado não calcula). Comissão que um vendedor gerou no
/// período: total de vendas × percentual efetivo. % efetivo = cad_vendedores.COMISSAO se &gt; 0,
/// senão o da tabela cad_comissoes apontada por IDCOMISSAO.
/// </summary>
public sealed record ApuracaoComissao
{
    public int IdVendedor { get; init; }
    public string Vendedor { get; init; } = "";
    public int QtdPedidos { get; init; }
    public decimal TotalVendas { get; init; }
    public decimal Percentual { get; init; }
    public decimal Comissao { get; init; }
}

/// <summary>Filtro da apuração (período + status de venda considerados).</summary>
public sealed record ApuracaoFiltro(string DataInicio, string DataFim);

public interface IComissaoApuracaoRepository
{
    /// <summary>Apura comissões por vendedor no período (pedidos de saída Confirmado/Faturado).</summary>
    Task<IReadOnlyList<ApuracaoComissao>> ApurarAsync(ApuracaoFiltro filtro, CancellationToken ct = default);
}
