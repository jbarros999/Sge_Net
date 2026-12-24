using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Dashboard;

namespace SGe.Net.Infrastructure.Dashboard;

/// <summary>
/// Monta o resumo da Área de Trabalho (home) a partir de dados reais (Dapper). Datas em arq_creceber/
/// arq_cpagar/arq_cheques/arq_pedidos são EPOCH (int); arq_loterecto.DataColheita é DATE. Os limiares de
/// janela (hoje/7/30 dias, mês) são calculados no servidor e passados parametrizados — sem identificadores
/// vindos de entrada do usuário (sem injeção).
/// </summary>
public sealed class DashboardRepository(string connectionString) : IDashboardRepository
{
    // Status cancelado/inativo a excluir das contas em aberto (receber: 34 cancelado, 2 inativo; pagar: 30, 2).
    private const int RecCancelado = 34, PagCancelado = 30, Inativo = 2;
    // Cheques "a compensar": Pendente 14, Depósito 11, Reapresentação 12, Temporário 17.
    private static readonly int[] ChequePendente = [14, 11, 12, 17];
    // Pedido saída = idTipo 1; Aberto 62; Faturado 64/68. Produto ativo = idStatus 73. Lote MP aberto = 220.

    public async Task<DashboardResumo> ObterResumoAsync(DashboardFiltro filtro, CancellationToken ct = default)
    {
        var now = DateTimeOffset.Now;
        var hoje = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, now.Offset);
        long t0 = hoje.ToUnixTimeSeconds();                 // início de hoje
        long t1 = hoje.AddDays(1).ToUnixTimeSeconds();       // início de amanhã
        long t7 = hoje.AddDays(8).ToUnixTimeSeconds();       // fim da janela "próx. 7 dias" (amanhã..+7)
        long t30 = hoje.AddDays(31).ToUnixTimeSeconds();     // fim da janela "próx. 30 dias"
        var mesIni = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, now.Offset);
        long m0 = mesIni.ToUnixTimeSeconds();
        long m1 = mesIni.AddMonths(1).ToUnixTimeSeconds();
        DateTime mesIniData = new(now.Year, now.Month, 1);
        DateTime mesFimData = mesIniData.AddMonths(1);

        var par = new { t0, t1, t7, t30, m0, m1, mesIniData, mesFimData, RecCancelado, PagCancelado, Inativo, ChequePendente };

        await using var cnn = new MySqlConnection(connectionString);

        ContasResumo? receber = filtro.Receber ? await ContasAsync(cnn, "arq_creceber", "DataReceber", RecCancelado, par, ct) : null;
        ContasResumo? pagar = filtro.Pagar ? await ContasAsync(cnn, "arq_cpagar", "DataPagar", PagCancelado, par, ct) : null;

        ChequesResumo? cheques = !filtro.Cheques ? null : await cnn.QuerySingleAsync<ChequesResumo>(new CommandDefinition($"""
            SELECT
              COUNT(*) AS PendentesQtd, COALESCE(SUM(Valor),0) AS PendentesValor,
              COUNT(CASE WHEN d>0 AND d<@t0 THEN 1 END) AS VencidosQtd,
              COALESCE(SUM(CASE WHEN d>0 AND d<@t0 THEN Valor END),0) AS VencidosValor,
              COUNT(CASE WHEN d>=@t0 AND d<@t30 THEN 1 END) AS Prox30Qtd,
              COALESCE(SUM(CASE WHEN d>=@t0 AND d<@t30 THEN Valor END),0) AS Prox30Valor
            FROM (SELECT Valor, COALESCE(NULLIF(DataVencimento,0), NULLIF(DataBomPara,0), 0) AS d
                  FROM arq_cheques WHERE idStatus IN @ChequePendente) q
            """, par, cancellationToken: ct));

        EstoqueResumo? estoque = null;
        if (filtro.Estoque)
        {
            estoque = await cnn.QuerySingleAsync<EstoqueResumo>(new CommandDefinition("""
                SELECT
                  COUNT(CASE WHEN QuantEstoque=0 THEN 1 END) AS Zerados,
                  COUNT(CASE WHEN EstMinimo>0 AND QuantEstoque<EstMinimo THEN 1 END) AS AbaixoMinimo,
                  COUNT(CASE WHEN QuantEstoque<0 THEN 1 END) AS Negativos,
                  COALESCE(SUM(QuantEstoque*CustoMedio),0) AS ValorPosicao
                FROM cad_produtos WHERE idStatus=73
                """, cancellationToken: ct));
            var criticos = (await cnn.QueryAsync<EstoqueCriticoItem>(new CommandDefinition("""
                SELECT COALESCE(CODIGO,'') AS Codigo, COALESCE(DESCRESTOQUE,'') AS Descricao,
                       CAST(QuantEstoque AS DECIMAL(14,3)) AS Saldo, CAST(EstMinimo AS DECIMAL(14,3)) AS Minimo
                FROM cad_produtos
                WHERE idStatus=73 AND (QuantEstoque<=0 OR (EstMinimo>0 AND QuantEstoque<EstMinimo))
                ORDER BY CASE WHEN QuantEstoque<0 THEN 0 WHEN QuantEstoque=0 THEN 1 ELSE 2 END,
                         (QuantEstoque - EstMinimo) ASC
                LIMIT 8
                """, cancellationToken: ct))).AsList();
            estoque = estoque with { Itens = criticos };
        }

        VendasResumo? vendas = !filtro.Vendas ? null : await cnn.QuerySingleAsync<VendasResumo>(new CommandDefinition("""
            SELECT
              (SELECT COUNT(*) FROM arq_pedidos WHERE idTipo=1 AND idStatus=62) AS AbertosQtd,
              (SELECT COALESCE(SUM(TotalPedido),0) FROM arq_pedidos WHERE idTipo=1 AND idStatus=62) AS AbertosValor,
              (SELECT COUNT(*) FROM arq_pedidos WHERE idTipo=1 AND idStatus IN (64,68)
                 AND DataFaturamento>=@m0 AND DataFaturamento<@m1) AS FaturadosMesQtd,
              (SELECT COALESCE(SUM(TotalPedido),0) FROM arq_pedidos WHERE idTipo=1 AND idStatus IN (64,68)
                 AND DataFaturamento>=@m0 AND DataFaturamento<@m1) AS FaturadosMesValor,
              (SELECT COUNT(*) FROM arq_pedidos WHERE idTipo=1 AND DataPedido>=@m0 AND DataPedido<@m1) AS PedidosMesQtd,
              (SELECT COUNT(*) FROM arq_loterecto WHERE DataColheita>=@mesIniData AND DataColheita<@mesFimData) AS LotesMesQtd,
              (SELECT COALESCE(SUM(ValorTotal),0) FROM arq_loterecto WHERE DataColheita>=@mesIniData AND DataColheita<@mesFimData) AS LotesMesValor,
              (SELECT COUNT(*) FROM arq_loterecto WHERE idStatus=220) AS LotesAbertosQtd
            """, par, cancellationToken: ct));

        return new DashboardResumo
        {
            MesReferencia = mesIni.ToString("MM/yyyy"),
            Receber = receber,
            Pagar = pagar,
            Cheques = cheques,
            Estoque = estoque,
            Vendas = vendas,
        };
    }

    private static Task<ContasResumo> ContasAsync(
        MySqlConnection cnn, string tabela, string dataCol, int cancelado, object par, CancellationToken ct) =>
        cnn.QuerySingleAsync<ContasResumo>(new CommandDefinition($"""
            SELECT
              COALESCE(SUM(CASE WHEN d<@t0 THEN Valor END),0) AS VencidoValor,
              COUNT(CASE WHEN d<@t0 THEN 1 END) AS VencidoQtd,
              COALESCE(SUM(CASE WHEN d>=@t0 AND d<@t1 THEN Valor END),0) AS HojeValor,
              COUNT(CASE WHEN d>=@t0 AND d<@t1 THEN 1 END) AS HojeQtd,
              COALESCE(SUM(CASE WHEN d>=@t1 AND d<@t7 THEN Valor END),0) AS Prox7Valor,
              COUNT(CASE WHEN d>=@t1 AND d<@t7 THEN 1 END) AS Prox7Qtd,
              COALESCE(SUM(CASE WHEN d>=@t1 AND d<@t30 THEN Valor END),0) AS Prox30Valor,
              COUNT(CASE WHEN d>=@t1 AND d<@t30 THEN 1 END) AS Prox30Qtd,
              COALESCE(SUM(Valor),0) AS AbertoTotal, COUNT(*) AS AbertoQtd
            FROM (SELECT Valor, COALESCE({dataCol},0) AS d FROM {tabela}
                  WHERE Pago='N' AND idStatus NOT IN ({cancelado},@Inativo)) q
            """, par, cancellationToken: ct));
}
