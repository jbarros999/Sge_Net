namespace SGe.Net.Domain.Fiscal;

/// <summary>
/// Porta (Domain) para carregar as regras fiscais dirigidas por dados.
/// A implementação (Infrastructure) lê de <c>tab_sittrib</c> / <c>tab_csosn</c> do MySQL.
/// O Domain calcula; os parâmetros e flags vêm daqui — nunca hardcodar CST no C#.
/// </summary>
public interface IRegrasFiscaisRepository
{
    /// <summary>Regra da Situação Tributária pelo código (CST/CSOSN). Null se não existir.</summary>
    RegraFiscal? ObterPorCst(string cst);

    /// <summary>Regra da Situação Tributária pelo id (tab_sittrib.idSitTrib) — usado pelo item de pedido.</summary>
    RegraFiscal? ObterPorIdSitTrib(int idSitTrib);
}
