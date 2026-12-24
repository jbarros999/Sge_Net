using SGe.Net.Application.Common;
using SGe.Net.Domain.Estoque;

namespace SGe.Net.Application.Estoque;

/// <summary>
/// Movimento manual de estoque (rotina 29) — entrada/saída/quebra avulsa com justificativa.
/// Fiel ao clsEstoque: valida qtde &gt; 0, justificativa obrigatória, e saída/quebra não pode exceder o saldo.
/// </summary>
public sealed class EstoqueService(IEstoqueRepository repo)
{
    public Task<SaldoProduto?> ObterSaldoAsync(int idProduto, CancellationToken ct = default) =>
        repo.ObterSaldoAsync(idProduto, ct);

    public Task<IReadOnlyList<MovimentoEstoqueItem>> ListarMovimentosAsync(int idProduto, int limite = 50, CancellationToken ct = default) =>
        repo.ListarMovimentosAsync(idProduto, limite, ct);

    /// <summary>Valida e lança o movimento; retorna o saldo atualizado do produto.</summary>
    public async Task<SaldoProduto> MovimentarAsync(MovimentoEstoqueInput dto, CancellationToken ct = default)
    {
        OperacaoEstoque op = ParseOperacao(dto.Operacao);

        var erros = new List<string>();
        if (dto.IdProduto <= 0) erros.Add("Selecione o produto.");
        if (dto.Quantidade <= 0) erros.Add("A quantidade de movimentação deve ser maior que zero.");
        if (string.IsNullOrWhiteSpace(dto.Justificativa)) erros.Add("A justificativa é obrigatória.");
        if (erros.Count > 0) throw new ValidacaoException(erros);

        SaldoProduto? saldo = await repo.ObterSaldoAsync(dto.IdProduto, ct);
        if (saldo is null) throw new ValidacaoException(new[] { "Produto não encontrado." });

        // Fiel ao legado (clsEstoque.funValidate:974): saída/quebra não pode exceder o estoque atual.
        if (op is OperacaoEstoque.Saida or OperacaoEstoque.Quebra && dto.Quantidade > saldo.QuantEstoque)
        {
            string verbo = op == OperacaoEstoque.Quebra ? "quebra" : "saída";
            throw new ValidacaoException(new[]
            {
                $"A quantidade para {verbo} ({dto.Quantidade:0.###}) não pode ser maior que o estoque atual ({saldo.QuantEstoque:0.###}).",
            });
        }

        await repo.MovimentarManualAsync(new MovimentoManualEstoque
        {
            IdProduto = dto.IdProduto,
            Operacao = op,
            Quantidade = dto.Quantidade,
            CustoMedio = dto.CustoMedio,
            Documento = dto.Documento ?? "",
            Justificativa = dto.Justificativa ?? "",
        }, ct);

        return (await repo.ObterSaldoAsync(dto.IdProduto, ct))!;
    }

    private static OperacaoEstoque ParseOperacao(string? op) => (op ?? "").Trim().ToLowerInvariant() switch
    {
        "entrada" => OperacaoEstoque.Entrada,
        "saida" or "saída" => OperacaoEstoque.Saida,
        "quebra" => OperacaoEstoque.Quebra,
        _ => throw new ValidacaoException(new[] { "Operação inválida (use Entrada, Saída ou Quebra)." }),
    };
}
