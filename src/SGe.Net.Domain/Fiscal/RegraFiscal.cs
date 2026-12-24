namespace SGe.Net.Domain.Fiscal;

/// <summary>
/// Regra fiscal de uma Situação Tributária — espelho de uma linha de <c>tab_sittrib</c>.
///
/// Pilar do desenho original do SGe: a tributação é <b>dirigida por dados</b>, não por
/// <c>if</c> hardcoded. As fórmulas de cálculo são genéricas; o que muda por operação
/// (tem ICMS? tem ST? é isento?) vem desta regra, carregada da tabela via
/// <see cref="IRegrasFiscaisRepository"/>.
/// </summary>
/// <param name="Cst">Código da Situação Tributária (ex.: "000", "010", "040").</param>
/// <param name="Isento">Entra no total de ICMS Isento (tab_sittrib.Isento = 'S').</param>
/// <param name="TemIcms">Permite/exige cálculo de ICMS próprio (tab_sittrib.ICMS = 'S').</param>
/// <param name="TemIcmsSt">Dispara o cálculo de ICMS-ST (tab_sittrib.ICMSSubst = 'S'; casa com CST 010).</param>
/// <param name="TemIpi">Habilita IPI (tab_sittrib.IPI = 'S').</param>
public sealed record RegraFiscal(
    string Cst,
    bool Isento,
    bool TemIcms,
    bool TemIcmsSt,
    bool TemIpi);
