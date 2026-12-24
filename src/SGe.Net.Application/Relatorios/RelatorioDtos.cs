using SGe.Net.Domain.Common;

namespace SGe.Net.Application.Relatorios;

/// <summary>Posição de estoque de um produto (saldo atual × custo). Init-props: Dapper coage unsigned/smallint.</summary>
public sealed record EstoquePosicaoDto
{
    public int IdProduto { get; init; }
    public string Codigo { get; init; } = "";
    public string Produto { get; init; } = "";
    public decimal QuantEstoque { get; init; }
    public decimal PrecoCusto { get; init; }
    public decimal ValorTotal { get; init; }
}

/// <summary>Movimento de estoque (linha do razonete arq_estoque).</summary>
public sealed record EstoqueMovimentoDto
{
    public long Data { get; init; }
    public string Documento { get; init; } = "";
    public string Justificativa { get; init; } = "";
    public decimal Entrada { get; init; }
    public decimal Saida { get; init; }
    public decimal SaldoAtual { get; init; }
}

/// <summary>Linha do boletim de produção (OP + produto + quantidades).</summary>
public sealed record BoletimProducaoDto
{
    public int IdProducao { get; init; }
    public string Produto { get; init; } = "";
    public decimal QuantPedida { get; init; }
    public decimal QuantBaixa { get; init; }
    public long Data { get; init; }
    public string Status { get; init; } = "";
    public int QtdLotes { get; init; }
}

public interface IRelatorioRepository
{
    Task<PagedResult<EstoquePosicaoDto>> EstoquePosicaoAsync(string? termo, int pagina, int tamanho, CancellationToken ct = default);
    Task<IReadOnlyList<EstoqueMovimentoDto>> EstoqueMovimentoAsync(int idProduto, string dataInicio, string dataFim, CancellationToken ct = default);
    Task<IReadOnlyList<BoletimProducaoDto>> BoletimProducaoAsync(string dataInicio, string dataFim, CancellationToken ct = default);
}
