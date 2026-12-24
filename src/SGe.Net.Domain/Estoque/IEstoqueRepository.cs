namespace SGe.Net.Domain.Estoque;

/// <summary>Um item a movimentar no estoque (produto + quantidade + unidade + preço unitário).
/// O preço é usado no recálculo do custo médio ponderado na ENTRADA (compra).</summary>
public sealed record MovimentoItem(int IdProduto, decimal Quantidade, int IdUnidade, string Unidade, decimal PrecoUnitario);

/// <summary>
/// Movimento de estoque (arq_estoque) — ledger com saldo corrente em cad_produtos.QuantEstoque.
/// Disparado no Confirmar do pedido (baixa na saída, entrada na compra), gated pela natureza.
/// </summary>
public interface IEstoqueRepository
{
    /// <summary>True se já há movimento gerado para o pedido (idempotência via Documento).</summary>
    Task<bool> ExisteMovimentoAsync(int idPedido, CancellationToken ct = default);

    /// <summary>
    /// Lança os movimentos do pedido: saída = baixa (−qtd), entrada = crédito (+qtd). Grava arq_estoque
    /// (SaldoAnterior/Entrada|Saida/SaldoAtual) e atualiza cad_produtos.QuantEstoque, numa transação.
    /// </summary>
    Task MovimentarPedidoAsync(int idPedido, int idNatureza, bool entrada, IReadOnlyList<MovimentoItem> itens, CancellationToken ct = default);

    /// <summary>Estorna os movimentos do pedido (lança o oposto e restaura o saldo). Usado no cancelamento da nota.</summary>
    Task EstornarPedidoAsync(int idPedido, CancellationToken ct = default);

    /// <summary>Reverte e EXCLUI os movimentos do pedido (restaura QuantEstoque e apaga as linhas de
    /// arq_estoque) — usado ao reabrir um pedido Confirmado, p/ o re-confirmar gerar do zero.</summary>
    Task ExcluirDoPedidoAsync(int idPedido, CancellationToken ct = default);

    // ---- Movimento manual (rotina 29) ----

    /// <summary>Saldo corrente + custo do produto (cad_produtos) p/ a tela de movimento manual.</summary>
    Task<SaldoProduto?> ObterSaldoAsync(int idProduto, CancellationToken ct = default);

    /// <summary>Saldo corrente (QuantEstoque) de vários produtos de uma vez — p/ validar disponibilidade na venda.</summary>
    Task<IReadOnlyDictionary<int, decimal>> ObterSaldosAsync(IReadOnlyCollection<int> idProdutos, CancellationToken ct = default);

    /// <summary>Extrato (razonete) dos últimos movimentos de um produto em arq_estoque.</summary>
    Task<IReadOnlyList<MovimentoEstoqueItem>> ListarMovimentosAsync(int idProduto, int limite = 50, CancellationToken ct = default);

    /// <summary>
    /// Lança um movimento MANUAL (entrada/saída/quebra) em arq_estoque (natureza 525) e atualiza
    /// cad_produtos.QuantEstoque (e CustoMedio, se informado na entrada), numa transação. Saída/quebra
    /// não pode exceder o saldo. Retorna o novo saldo.
    /// </summary>
    Task<decimal> MovimentarManualAsync(MovimentoManualEstoque mov, CancellationToken ct = default);
}
