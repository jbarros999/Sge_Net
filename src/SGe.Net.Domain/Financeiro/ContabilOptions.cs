namespace SGe.Net.Domain.Financeiro;

/// <summary>
/// Parâmetros contábeis (seção de config "Contabil"). No legado as contas de ajuste eram FIXAS
/// (desconto Receber 82/25/312, juros 25/68/320; Pagar 22/81/311 e 69/22/321) — aqui são
/// configuráveis e nascem ZERADAS (0 = não gera lançamento de ajuste), porque o plano de contas do
/// sisger_e é diferente. Serão preenchidas quando o cadastro contábil (Fase 6) existir.
/// </summary>
public sealed class ContabilOptions
{
    public const string Secao = "Contabil";

    /// <summary>idStatus do lançamento (legado = 135).</summary>
    public int StatusLancto { get; init; } = 135;
    /// <summary>Empresa do lançamento.</summary>
    public int IdEmpresa { get; init; } = 24;

    // Ajuste de DESCONTO (0 = desligado).
    public int DescontoReceberDeb { get; init; }
    public int DescontoReceberCred { get; init; }
    public int DescontoReceberTrans { get; init; }
    public int DescontoPagarDeb { get; init; }
    public int DescontoPagarCred { get; init; }
    public int DescontoPagarTrans { get; init; }
    // Ajuste de JUROS (0 = desligado).
    public int JurosReceberDeb { get; init; }
    public int JurosReceberCred { get; init; }
    public int JurosReceberTrans { get; init; }
    public int JurosPagarDeb { get; init; }
    public int JurosPagarCred { get; init; }
    public int JurosPagarTrans { get; init; }

    /// <summary>Contas (déb/créd/transação) do lançamento de desconto para o tipo. (0,0,0) = desligado.</summary>
    public (int Deb, int Cred, int Trans) Desconto(TipoConta tipo) => tipo == TipoConta.Receber
        ? (DescontoReceberDeb, DescontoReceberCred, DescontoReceberTrans)
        : (DescontoPagarDeb, DescontoPagarCred, DescontoPagarTrans);

    /// <summary>Contas (déb/créd/transação) do lançamento de juros para o tipo. (0,0,0) = desligado.</summary>
    public (int Deb, int Cred, int Trans) Juros(TipoConta tipo) => tipo == TipoConta.Receber
        ? (JurosReceberDeb, JurosReceberCred, JurosReceberTrans)
        : (JurosPagarDeb, JurosPagarCred, JurosPagarTrans);
}
