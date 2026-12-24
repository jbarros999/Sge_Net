using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Fiscal;

namespace SGe.Net.Infrastructure.Fiscal;

/// <summary>
/// Apuração fiscal (ICMS/IPI) lendo arq_livrofiscal (idStatus 185) no período, agrupado por CFOP —
/// fonte alimentada pelo Confirmar da nota (F0). DataLivroFiscal é epoch (segundos). Espelha o SELECT
/// do clsRegApuracao2/clsPRegApuracaoIcms; o cálculo dos subtotais/imposto fica no Domain (puro/testável).
/// </summary>
public sealed class ApuracaoFiscalRepository(string connectionString) : IApuracaoFiscalRepository
{
    public async Task<IReadOnlyList<CfopAgregado>> BuscarAgregadosPorCfopAsync(ApuracaoFiscalFiltro filtro, CancellationToken ct = default)
    {
        // CFOP da linha = CFOP1 do livro; fallback na natureza (CN.CFOP) p/ linhas antigas sem CFOP1 — fiel
        // ao clsRegApuracao2 (LEFT JOIN cad_naturezas ON idNatureza1). DataLivroFiscal é epoch (segundos).
        const string sql = """
            SELECT COALESCE(NULLIF(lf.CFOP1,''), NULLIF(n.CFOP,''), '0') AS Cfop,
                   CAST(SUM(lf.Total)                AS DECIMAL(14,2)) AS ValorContabil,
                   CAST(SUM(lf.TotICMSBaseCalc)      AS DECIMAL(14,2)) AS IcmsBase,
                   CAST(SUM(lf.TotICMSValor)         AS DECIMAL(14,2)) AS IcmsValor,
                   CAST(SUM(lf.TotICMSValorIsento)   AS DECIMAL(14,2)) AS IcmsIsentas,
                   CAST(SUM(lf.TotICMSValorOutros)   AS DECIMAL(14,2)) AS IcmsOutras,
                   CAST(SUM(lf.TotIPIBaseCalc)       AS DECIMAL(14,2)) AS IpiBase,
                   CAST(SUM(lf.TotIPIValor)          AS DECIMAL(14,2)) AS IpiValor,
                   CAST(SUM(lf.TotIPIValorIsento)    AS DECIMAL(14,2)) AS IpiIsentas,
                   CAST(SUM(lf.TotIPIValorOutros)    AS DECIMAL(14,2)) AS IpiOutras
            FROM arq_livrofiscal lf
            LEFT JOIN cad_naturezas n ON n.idNatureza = lf.idNatureza1
            WHERE lf.idStatus = 185
              AND lf.DataLivroFiscal BETWEEN UNIX_TIMESTAMP(@ini) AND UNIX_TIMESTAMP(@fim)
            GROUP BY COALESCE(NULLIF(lf.CFOP1,''), NULLIF(n.CFOP,''), '0')
            """;
        await using var cnn = new MySqlConnection(connectionString);
        var par = new { ini = filtro.DataInicio + " 00:00:00", fim = filtro.DataFim + " 23:59:59" };
        var linhas = await cnn.QueryAsync<CfopAgregado>(new CommandDefinition(sql, par, cancellationToken: ct));
        return linhas.AsList();
    }
}
