using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using DFe.Classes.Entidades;
using DFe.Classes.Flags;
using NFe.Classes.Servicos.Tipos;
using NFe.Servicos;
using NFe.Utils;
using SGe.Net.Application.Common;
using SGe.Net.Application.Nfe;
using SGe.Net.Domain.Empresas;
using SGe.Net.Domain.Nfe;

namespace SGe.Net.Infrastructure.Nfe;

/// <summary>
/// Provedor real via Zeus.Net.NFe: gera o XML no leiaute oficial, assina com o certificado A1 (.pfx) e
/// transmite à SEFAZ (autorização síncrona / cancelamento por evento). Sem certificado configurado,
/// falha com mensagem clara (não emite). Schemas XSD não são validados aqui (ValidarSchemas=false).
/// </summary>
public sealed class ZeusNfeProvider(NfeOptions options) : INfeProvider
{
    public string GerarXml(Emitente emitente, NotaNfe nota, string chave, int ambiente) =>
        ZeusNfeBuilder.GerarXml(emitente, nota, chave, ambiente);

    public Task<ResultadoTransmissaoNfe> TransmitirAsync(Emitente emitente, NotaNfe nota, string chave, int ambiente,
        CancellationToken ct = default)
    {
        X509Certificate2 cert = CarregarCertificado(emitente.Cnpj);
        var cfg = NovaConfig(Uf(emitente.CodUf), ambiente);
        var nfeObj = ZeusNfeBuilder.Construir(emitente, nota, chave, ambiente);

        using var servicos = new ServicosNFe(cfg, cert);
        var ret = servicos.NFeAutorizacao(1, IndicadorSincronizacao.Sincrono, [nfeObj], false);

        var prot = ret?.Retorno?.protNFe?.infProt;
        int cStat = prot?.cStat ?? ret?.Retorno?.cStat ?? 0;
        bool autorizada = cStat == 100;
        string motivo = prot?.xMotivo ?? ret?.Retorno?.xMotivo ?? "Sem retorno da SEFAZ.";
        string protocolo = prot?.nProt.ToString() ?? "";
        string recibo = ret?.Retorno?.infRec?.nRec.ToString() ?? "";
        string xml = ret?.RetornoCompletoStr ?? ret?.EnvioStr ?? GerarXml(emitente, nota, chave, ambiente);

        return Task.FromResult(new ResultadoTransmissaoNfe(autorizada, cStat, motivo, protocolo, recibo, xml));
    }

    public Task<ResultadoCancelamentoNfe> CancelarAsync(string chave, string protocolo, string justificativa,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(protocolo))
            throw Erro("Sem protocolo de autorização — não é possível cancelar a NF-e na SEFAZ.");

        int cufNum = int.TryParse(chave.Length >= 2 ? chave[..2] : "", out var u) ? u : 35;
        Estado estado = Enum.IsDefined(typeof(Estado), cufNum) ? (Estado)cufNum : Estado.SP;
        string cnpj = chave.Length >= 20 ? chave.Substring(6, 14) : "";
        X509Certificate2 cert = CarregarCertificado(cnpj);

        var cfg = NovaConfig(estado, options.Ambiente);
        using var servicos = new ServicosNFe(cfg, cert);
        var ret = servicos.RecepcaoEventoCancelamento(1, 1, protocolo, chave, justificativa, cnpj, null);

        string retStr = ret?.RetornoCompletoStr ?? ret?.RetornoStr ?? "";
        int cStat = ExtrairInt(retStr, "cStat");
        bool ok = cStat is 135 or 136 or 155;
        string nProt = Regex.Match(retStr, "<nProt>(\\d+)</nProt>") is { Success: true } m ? m.Groups[1].Value : protocolo;
        return Task.FromResult(new ResultadoCancelamentoNfe(ok, cStat, Extrair(retStr, "xMotivo"), nProt));
    }

    /// <summary>
    /// Carrega o certificado A1 na ordem: (1) thumbprint no store do Windows; (2) arquivo .pfx;
    /// (3) auto-localização no store pelo CNPJ do emitente. Falha com mensagem clara se nada configurado.
    /// </summary>
    private X509Certificate2 CarregarCertificado(string? cnpjEmitente = null)
    {
        // 1) Thumbprint explícito (store Pessoal/My) — preferido
        if (!string.IsNullOrWhiteSpace(options.CertificadoThumbprint))
            return DoStore(c => string.Equals(LimparThumb(c.Thumbprint), LimparThumb(options.CertificadoThumbprint),
                       StringComparison.OrdinalIgnoreCase))
                ?? throw Erro($"Certificado com thumbprint '{options.CertificadoThumbprint}' não encontrado "
                       + "no repositório do Windows (CurrentUser/LocalMachine → Pessoal), ou sem chave privada/expirado.");

        // 2) Arquivo .pfx
        if (!string.IsNullOrWhiteSpace(options.CertificadoPath) && File.Exists(options.CertificadoPath))
        {
            try
            {
                return X509CertificateLoader.LoadPkcs12(File.ReadAllBytes(options.CertificadoPath),
                    options.CertificadoSenha, X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.Exportable);
            }
            catch (Exception) { throw Erro("Falha ao abrir o certificado A1 (.pfx). Verifique o arquivo e a senha configurados."); }
        }

        // 3) Auto pelo CNPJ do emitente no subject (store Pessoal/My)
        string cnpj = new string((cnpjEmitente ?? "").Where(char.IsDigit).ToArray());
        if (cnpj.Length == 14)
            return DoStore(c => new string(c.Subject.Where(char.IsDigit).ToArray()).Contains(cnpj))
                ?? throw Erro($"Nenhum certificado A1 com CNPJ {cnpj} encontrado no repositório do Windows "
                       + "(Pessoal). Informe Nfe:CertificadoThumbprint para selecionar manualmente.");

        throw Erro("Certificado A1 não configurado. Defina Nfe:CertificadoThumbprint (cert instalado no Windows) "
            + "ou Nfe:CertificadoPath + Nfe:CertificadoSenha (.pfx), via User Secrets.");
    }

    /// <summary>Procura no store Pessoal (CurrentUser e depois LocalMachine) um cert válido com chave privada.</summary>
    private static X509Certificate2? DoStore(Func<X509Certificate2, bool> filtro)
    {
        foreach (var local in new[] { StoreLocation.CurrentUser, StoreLocation.LocalMachine })
        {
            using var store = new X509Store(StoreName.My, local);
            try { store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly); }
            catch { continue; }
            foreach (var c in store.Certificates)
                if (c.HasPrivateKey && c.NotAfter >= DateTime.Now && filtro(c))
                    return c;
        }
        return null;
    }

    private static string LimparThumb(string? t) =>
        new string((t ?? "").Where(char.IsLetterOrDigit).ToArray());

    private static ConfiguracaoServico NovaConfig(Estado uf, int ambiente) => new()
    {
        cUF = uf,
        tpAmb = ambiente == 1 ? TipoAmbiente.Producao : TipoAmbiente.Homologacao,
        ModeloDocumento = ModeloDocumento.NFe,
        VersaoLayout = VersaoServico.Versao400,
        VersaoNFeAutorizacao = VersaoServico.Versao400,
        DefineVersaoServicosAutomaticamente = false,
        ValidarSchemas = false,
    };

    private static Estado Uf(int cuf) => Enum.IsDefined(typeof(Estado), cuf) ? (Estado)cuf : Estado.SP;
    private static int ExtrairInt(string xml, string tag) =>
        Regex.Match(xml, $"<{tag}>(\\d+)</{tag}>") is { Success: true } m ? int.Parse(m.Groups[1].Value) : 0;
    private static string Extrair(string xml, string tag) =>
        Regex.Match(xml, $"<{tag}>(.*?)</{tag}>") is { Success: true } m ? m.Groups[1].Value : "";
    private static ValidacaoException Erro(string msg) => new([msg]);
}
