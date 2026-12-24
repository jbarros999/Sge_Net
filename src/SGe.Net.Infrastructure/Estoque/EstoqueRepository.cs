using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Estoque;

namespace SGe.Net.Infrastructure.Estoque;

/// <summary>
/// Movimento de estoque (arq_estoque) via Dapper. Saldo corrente fica em cad_produtos.QuantEstoque;
/// cada movimento grava SaldoAnterior/Entrada|Saida/SaldoAtual. Documento = idPedido (idempotência/estorno).
/// </summary>
public sealed class EstoqueRepository(string connectionString) : IEstoqueRepository
{
    public async Task<bool> ExisteMovimentoAsync(int idPedido, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        int n = await cnn.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM arq_estoque WHERE Documento = @doc", new { doc = idPedido.ToString() }, cancellationToken: ct));
        return n > 0;
    }

    public async Task MovimentarPedidoAsync(int idPedido, int idNatureza, bool entrada,
        IReadOnlyList<MovimentoItem> itens, CancellationToken ct = default)
    {
        if (itens.Count == 0) return;
        long agora = DateTimeOffset.Now.ToUnixTimeSeconds();
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        foreach (MovimentoItem it in itens)
        {
            if (entrada)
            {
                // Entrada (compra): crédito no saldo + recálculo do CUSTO MÉDIO ponderado, fiel ao
                // funGravaEstoque do legado (CLSLPEDIDO:2590-2599) e ao que a NF de Fornecedor (132) já faz.
                var prod = await cnn.QuerySingleOrDefaultAsync(new CommandDefinition(
                    "SELECT CAST(COALESCE(QuantEstoque,0) AS DECIMAL(14,3)) AS Saldo, CAST(COALESCE(CustoMedio,0) AS DECIMAL(14,3)) AS Custo FROM cad_produtos WHERE idProduto = @id",
                    new { id = it.IdProduto }, tx, cancellationToken: ct));
                decimal saldoAnterior = prod is null ? 0 : Convert.ToDecimal(prod.Saldo);
                decimal custoAnt = prod is null ? 0 : Convert.ToDecimal(prod.Custo);
                decimal saldoAtual = saldoAnterior + it.Quantidade;
                decimal custoMedio = saldoAtual > 0
                    ? (saldoAnterior * custoAnt + it.Quantidade * it.PrecoUnitario) / saldoAtual
                    : it.PrecoUnitario;

                await cnn.ExecuteAsync(new CommandDefinition("""
                    INSERT INTO arq_estoque (idGUID, idProduto, idUnidade, idNatureza, Documento, Data,
                        SaldoAnterior, Entrada, Saida, SaldoAtual, CustoMedio, PrecoCusto, Unidade, Justificativa)
                    VALUES (UUID(), @id, @un, @nat, @doc, @data, @ant, @ent, 0, @atual, @custo, @preco, @unstr, 'Pedido confirmado')
                    """, new
                {
                    id = it.IdProduto,
                    un = it.IdUnidade,
                    nat = idNatureza,
                    doc = idPedido.ToString(),
                    data = agora,
                    ant = saldoAnterior,
                    ent = it.Quantidade,
                    atual = saldoAtual,
                    custo = custoMedio,
                    preco = it.PrecoUnitario,
                    unstr = it.Unidade ?? "",
                }, tx, cancellationToken: ct));

                await cnn.ExecuteAsync(new CommandDefinition(
                    "UPDATE cad_produtos SET QuantEstoque = @atual, CustoMedio = @custo, PrecoCusto = @preco WHERE idProduto = @id",
                    new { atual = saldoAtual, custo = custoMedio, preco = it.PrecoUnitario, id = it.IdProduto }, tx, cancellationToken: ct));
            }
            else
            {
                // Saída (venda): baixa no saldo; custo não é alterado.
                decimal saldoAnterior = await cnn.ExecuteScalarAsync<decimal>(new CommandDefinition(
                    "SELECT CAST(COALESCE(QuantEstoque,0) AS DECIMAL(14,3)) FROM cad_produtos WHERE idProduto = @id",
                    new { id = it.IdProduto }, tx, cancellationToken: ct));
                decimal saldoAtual = saldoAnterior - it.Quantidade;

                await cnn.ExecuteAsync(new CommandDefinition("""
                    INSERT INTO arq_estoque (idGUID, idProduto, idUnidade, idNatureza, Documento, Data,
                        SaldoAnterior, Entrada, Saida, SaldoAtual, Unidade, Justificativa)
                    VALUES (UUID(), @id, @un, @nat, @doc, @data, @ant, 0, @sai, @atual, @unstr, 'Pedido confirmado')
                    """, new
                {
                    id = it.IdProduto,
                    un = it.IdUnidade,
                    nat = idNatureza,
                    doc = idPedido.ToString(),
                    data = agora,
                    ant = saldoAnterior,
                    sai = it.Quantidade,
                    atual = saldoAtual,
                    unstr = it.Unidade ?? "",
                }, tx, cancellationToken: ct));

                await cnn.ExecuteAsync(new CommandDefinition(
                    "UPDATE cad_produtos SET QuantEstoque = @atual WHERE idProduto = @id",
                    new { atual = saldoAtual, id = it.IdProduto }, tx, cancellationToken: ct));
            }
        }

        await tx.CommitAsync(ct);
    }

    public async Task ExcluirDoPedidoAsync(int idPedido, CancellationToken ct = default)
    {
        string doc = idPedido.ToString();
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        // Reverte o efeito líquido (Entrada−Saida) no saldo corrente e apaga as linhas do pedido.
        await cnn.ExecuteAsync(new CommandDefinition("""
            UPDATE cad_produtos cp
            JOIN (SELECT idProduto, SUM(Entrada - Saida) AS net FROM arq_estoque WHERE Documento = @doc GROUP BY idProduto) m
              ON m.idProduto = cp.idProduto
            SET cp.QuantEstoque = cp.QuantEstoque - m.net
            """, new { doc }, tx, cancellationToken: ct));
        await cnn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM arq_estoque WHERE Documento = @doc", new { doc }, tx, cancellationToken: ct));

        await tx.CommitAsync(ct);
    }

    public async Task EstornarPedidoAsync(int idPedido, CancellationToken ct = default)
    {
        long agora = DateTimeOffset.Now.ToUnixTimeSeconds();
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        // Movimentos originais do pedido (apenas os de confirmação, não estornos anteriores).
        var movimentos = await cnn.QueryAsync(new CommandDefinition("""
            SELECT idProduto, idUnidade AS IdUnidade, idNatureza AS IdNatureza, Unidade,
                   CAST(Entrada AS DECIMAL(14,3)) AS Entrada, CAST(Saida AS DECIMAL(14,3)) AS Saida
            FROM arq_estoque WHERE Documento = @doc AND Justificativa = 'Pedido confirmado'
            """, new { doc = idPedido.ToString() }, tx, cancellationToken: ct));

        foreach (var mv in movimentos)
        {
            int idProduto = Convert.ToInt32(mv.idProduto);
            decimal entOrig = Convert.ToDecimal(mv.Entrada);
            decimal saiOrig = Convert.ToDecimal(mv.Saida);

            decimal saldoAnterior = await cnn.ExecuteScalarAsync<decimal>(new CommandDefinition(
                "SELECT CAST(COALESCE(QuantEstoque,0) AS DECIMAL(14,3)) FROM cad_produtos WHERE idProduto = @id",
                new { id = idProduto }, tx, cancellationToken: ct));

            // Estorno = inverte: o que entrou, sai; o que saiu, entra.
            decimal ent = saiOrig;
            decimal sai = entOrig;
            decimal saldoAtual = saldoAnterior + ent - sai;

            await cnn.ExecuteAsync(new CommandDefinition("""
                INSERT INTO arq_estoque (idGUID, idProduto, idUnidade, idNatureza, Documento, Data,
                    SaldoAnterior, Entrada, Saida, SaldoAtual, Unidade, Justificativa)
                VALUES (UUID(), @id, @un, @nat, @doc, @data, @ant, @ent, @sai, @atual, @unstr, 'Estorno cancelamento')
                """, new
            {
                id = idProduto,
                un = Convert.ToInt32(mv.IdUnidade),
                nat = Convert.ToInt32(mv.IdNatureza),
                doc = idPedido.ToString(),
                data = agora,
                ant = saldoAnterior,
                ent,
                sai,
                atual = saldoAtual,
                unstr = (string)(mv.Unidade ?? ""),
            }, tx, cancellationToken: ct));

            await cnn.ExecuteAsync(new CommandDefinition(
                "UPDATE cad_produtos SET QuantEstoque = @atual WHERE idProduto = @id",
                new { atual = saldoAtual, id = idProduto }, tx, cancellationToken: ct));
        }

        await tx.CommitAsync(ct);
    }

    // ---- Movimento manual (rotina 29) ----

    public async Task<SaldoProduto?> ObterSaldoAsync(int idProduto, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.QuerySingleOrDefaultAsync<SaldoProduto>(new CommandDefinition("""
            SELECT p.idProduto AS IdProduto, COALESCE(p.CODIGO,'') AS Codigo, COALESCE(p.DescrEstoque,'') AS Descricao,
                   COALESCE(p.idUnidVolume,0) AS IdUnidade, COALESCE(u.Sigla,'') AS Unidade,
                   CAST(COALESCE(p.QuantEstoque,0) AS DECIMAL(14,3)) AS QuantEstoque,
                   CAST(COALESCE(p.CustoMedio,0) AS DECIMAL(14,3)) AS CustoMedio
            FROM cad_produtos p
            LEFT JOIN cad_unidades u ON u.idUnidade = p.idUnidVolume
            WHERE p.idProduto = @id
            """, new { id = idProduto }, cancellationToken: ct));
    }

    public async Task<IReadOnlyDictionary<int, decimal>> ObterSaldosAsync(IReadOnlyCollection<int> idProdutos, CancellationToken ct = default)
    {
        if (idProdutos.Count == 0) return new Dictionary<int, decimal>();
        await using var cnn = new MySqlConnection(connectionString);
        var rows = await cnn.QueryAsync(new CommandDefinition(
            "SELECT idProduto, CAST(COALESCE(QuantEstoque,0) AS DECIMAL(14,3)) AS Saldo FROM cad_produtos WHERE idProduto IN @ids",
            new { ids = idProdutos }, cancellationToken: ct));
        var dict = new Dictionary<int, decimal>();
        foreach (var r in rows) dict[Convert.ToInt32(r.idProduto)] = Convert.ToDecimal(r.Saldo);
        return dict;
    }

    public async Task<IReadOnlyList<MovimentoEstoqueItem>> ListarMovimentosAsync(int idProduto, int limite = 50, CancellationToken ct = default)
    {
        int lim = limite is < 1 or > 500 ? 50 : limite;
        await using var cnn = new MySqlConnection(connectionString);
        var itens = await cnn.QueryAsync<MovimentoEstoqueItem>(new CommandDefinition("""
            SELECT COALESCE(Data,0) AS Data, COALESCE(Documento,'') AS Documento,
                   CAST(COALESCE(Entrada,0) AS DECIMAL(14,3)) AS Entrada,
                   CAST(COALESCE(Saida,0) AS DECIMAL(14,3)) AS Saida,
                   CAST(COALESCE(SaldoAtual,0) AS DECIMAL(14,3)) AS SaldoAtual,
                   CAST(COALESCE(CustoMedio,0) AS DECIMAL(14,3)) AS CustoMedio,
                   COALESCE(Justificativa,'') AS Justificativa
            FROM arq_estoque WHERE idProduto = @id ORDER BY idEstoque DESC LIMIT @lim
            """, new { id = idProduto, lim }, cancellationToken: ct));
        return itens.AsList();
    }

    public async Task<decimal> MovimentarManualAsync(MovimentoManualEstoque mov, CancellationToken ct = default)
    {
        long agora = DateTimeOffset.Now.ToUnixTimeSeconds();
        bool entrada = mov.Operacao == OperacaoEstoque.Entrada;

        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        var prod = await cnn.QuerySingleOrDefaultAsync(new CommandDefinition("""
            SELECT CAST(COALESCE(QuantEstoque,0) AS DECIMAL(14,3)) AS Saldo,
                   CAST(COALESCE(CustoMedio,0) AS DECIMAL(14,3)) AS Custo,
                   COALESCE(idUnidVolume,0) AS IdUnidade, COALESCE(CODIGO,'') AS Codigo
            FROM cad_produtos WHERE idProduto = @id
            """, new { id = mov.IdProduto }, tx, cancellationToken: ct));
        decimal saldoAnterior = prod is null ? 0 : Convert.ToDecimal(prod.Saldo);
        decimal custoAnterior = prod is null ? 0 : Convert.ToDecimal(prod.Custo);
        int idUnidade = prod is null ? 0 : Convert.ToInt32(prod.IdUnidade);
        string codigo = prod is null ? "" : (string)prod.Codigo;

        // Saída e Quebra gravam na coluna Saida e debitam o saldo (fiel ao clsEstoque: Quebra = Saída).
        decimal ent = entrada ? mov.Quantidade : 0;
        decimal sai = entrada ? 0 : mov.Quantidade;
        decimal saldoAtual = saldoAnterior + ent - sai;

        // Na entrada com custo informado, corrige o custo médio; senão mantém o atual.
        bool atualizaCusto = entrada && mov.CustoMedio is > 0;
        decimal custoMov = atualizaCusto ? mov.CustoMedio!.Value : custoAnterior;

        await cnn.ExecuteAsync(new CommandDefinition("""
            INSERT INTO arq_estoque (idGUID, idProduto, idUnidade, idNatureza, Codigo, Documento, Data,
                SaldoAnterior, Entrada, Saida, SaldoAtual, CustoMedio, PrecoCusto, Unidade, Justificativa)
            VALUES (UUID(), @id, @un, @nat, @cod, @doc, @data,
                @ant, @ent, @sai, @atual, @custo, @custo, '', @just)
            """, new
        {
            id = mov.IdProduto,
            un = idUnidade,
            nat = MovimentoManualEstoque.NaturezaCorrecao,
            cod = codigo,
            doc = mov.Documento ?? "",
            data = agora,
            ant = saldoAnterior,
            ent,
            sai,
            atual = saldoAtual,
            custo = custoMov,
            just = mov.Justificativa ?? "",
        }, tx, cancellationToken: ct));

        string updateSql = atualizaCusto
            ? "UPDATE cad_produtos SET QuantEstoque = @atual, CustoMedio = @custo WHERE idProduto = @id"
            : "UPDATE cad_produtos SET QuantEstoque = @atual WHERE idProduto = @id";
        await cnn.ExecuteAsync(new CommandDefinition(updateSql,
            new { atual = saldoAtual, custo = custoMov, id = mov.IdProduto }, tx, cancellationToken: ct));

        await tx.CommitAsync(ct);
        return saldoAtual;
    }
}
