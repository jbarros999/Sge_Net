using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Fiscal;

namespace SGe.Net.Infrastructure.Fiscal;

/// <summary>
/// Implementação data-driven do repositório de regras fiscais — lê <c>tab_sittrib</c> do MySQL.
/// As colunas de flag são enum('S','N') no legado; aqui viram bool.
///
/// Nota (validada contra dados reais do sge_select): a flag <c>ICMS</c> NÃO gateia o cálculo de
/// ICMS próprio (ex.: CST 010 tem ICMS='N' mas calcula ICMS no VB6 via alíquota&gt;0). Por isso
/// <see cref="RegraFiscal.TemIcms"/> é informativa; o gate de cálculo é alíquota/incidência no item.
/// </summary>
public sealed class RegrasFiscaisRepository(string connectionString) : IRegrasFiscaisRepository
{
    private const string Sql =
        "SELECT Codigo, Isento, ICMS, ICMSSubst, IPI FROM tab_sittrib WHERE Codigo = @cst";
    private const string SqlPorId =
        "SELECT Codigo, Isento, ICMS, ICMSSubst, IPI FROM tab_sittrib WHERE idSitTrib = @id";

    public RegraFiscal? ObterPorCst(string cst) => Mapear(Sql, new { cst });

    public RegraFiscal? ObterPorIdSitTrib(int idSitTrib) => Mapear(SqlPorId, new { id = idSitTrib });

    private RegraFiscal? Mapear(string sql, object par)
    {
        using var cnn = new MySqlConnection(connectionString);
        var row = cnn.QuerySingleOrDefault(sql, par);
        if (row is null) return null;

        return new RegraFiscal(
            Cst: (string)row.Codigo,
            Isento: Flag(row.Isento),
            TemIcms: Flag(row.ICMS),
            TemIcmsSt: Flag(row.ICMSSubst),
            TemIpi: Flag(row.IPI));
    }

    private static bool Flag(object? valor) =>
        valor is string s && string.Equals(s, "S", StringComparison.OrdinalIgnoreCase);
}
