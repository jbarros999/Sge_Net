namespace SGe.Net.Application.Nfe;

/// <summary>
/// Configuração técnica da NF-e (seção "Nfe" em appsettings/User Secrets). Certificado e senha
/// ficam fora do repositório (User Secrets / variável de ambiente).
/// </summary>
public sealed class NfeOptions
{
    public const string Secao = "Nfe";

    /// <summary>Empresa emitente (cad_empresas.idEmpresa). Padrão: 24 (Select Green).</summary>
    public int IdEmpresa { get; set; } = 24;
    /// <summary>Ambiente SEFAZ: 1 produção, 2 homologação.</summary>
    public int Ambiente { get; set; } = 2;
    /// <summary>Série da NF-e.</summary>
    public int Serie { get; set; } = 1;
    /// <summary>Provedor de transmissão: "stub" (simulado) ou, futuramente, "openac".</summary>
    public string Provider { get; set; } = "stub";
    public string CertificadoPath { get; set; } = "";
    public string CertificadoSenha { get; set; } = "";
    /// <summary>Thumbprint do certificado A1 instalado no repositório do Windows (store "Pessoal"/My).
    /// Tem prioridade sobre o arquivo .pfx; se vazio, tenta localizar pelo CNPJ do emitente.</summary>
    public string CertificadoThumbprint { get; set; } = "";
}
