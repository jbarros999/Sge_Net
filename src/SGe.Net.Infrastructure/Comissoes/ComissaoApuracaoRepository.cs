using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Comissoes;

namespace SGe.Net.Infrastructure.Comissoes;

/// <summary>
/// Apuração de comissões (NOVO) via Dapper. Soma as vendas (pedidos de saída Confirmado 63 / Faturado 64/68)
/// por vendedor no período e aplica o % efetivo (cad_vendedores.COMISSAO, fallback na tabela cad_comissoes
/// via IDCOMISSAO). DataPedido é epoch.
/// </summary>
public sealed class ComissaoApuracaoRepository(string connectionString) : IComissaoApuracaoRepository
{
    public async Task<IReadOnlyList<ApuracaoComissao>> ApurarAsync(ApuracaoFiltro filtro, CancellationToken ct = default)
    {
        const string sql = """
            SELECT p.idVendedor AS IdVendedor,
                   COALESCE(c.RazaoSocial, CONCAT('Vendedor ', p.idVendedor)) AS Vendedor,
                   COUNT(*) AS QtdPedidos,
                   CAST(SUM(p.TotalPedido) AS DECIMAL(14,2)) AS TotalVendas,
                   CAST(MAX(COALESCE(NULLIF(v.COMISSAO,0), com.Comissao, 0)) AS DECIMAL(9,3)) AS Percentual,
                   CAST(SUM(p.TotalPedido) * MAX(COALESCE(NULLIF(v.COMISSAO,0), com.Comissao, 0)) / 100 AS DECIMAL(14,2)) AS Comissao
            FROM arq_pedidos p
            JOIN cad_status s ON s.idStatus = p.idStatus AND s.idRotina = 17
            LEFT JOIN cad_vendedores v ON v.idVendedor = p.idVendedor
            LEFT JOIN cad_correntistas c ON c.idCorrentista = v.idCorrentista
            LEFT JOIN cad_comissoes com ON com.idComissao = v.IDCOMISSAO
            WHERE p.idVendedor > 0
              AND p.idStatus IN (63, 64, 68)
              AND p.DataPedido BETWEEN UNIX_TIMESTAMP(@ini) AND UNIX_TIMESTAMP(@fim)
            GROUP BY p.idVendedor
            ORDER BY Comissao DESC, TotalVendas DESC
            """;
        await using var cnn = new MySqlConnection(connectionString);
        var par = new
        {
            ini = filtro.DataInicio + " 00:00:00",
            fim = filtro.DataFim + " 23:59:59",
        };
        var linhas = await cnn.QueryAsync<ApuracaoComissao>(new CommandDefinition(sql, par, cancellationToken: ct));
        return linhas.AsList();
    }
}
