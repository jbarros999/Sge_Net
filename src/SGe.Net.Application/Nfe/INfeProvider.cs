using SGe.Net.Domain.Empresas;
using SGe.Net.Domain.Nfe;

namespace SGe.Net.Application.Nfe;

/// <summary>
/// Abstração da comunicação com a SEFAZ. O <c>StubNfeProvider</c> simula a autorização (homologação
/// offline); um adapter real (OpenAC.Net.NFe + certificado A1) implementa a mesma interface no futuro.
/// </summary>
public interface INfeProvider
{
    /// <summary>Gera o XML da NF-e (leiaute oficial) sem assinar nem transmitir.</summary>
    string GerarXml(Emitente emitente, NotaNfe nota, string chave, int ambiente);

    /// <summary>Gera o XML, "assina" e "transmite" a NF-e. Retorna autorização/rejeição + XML.</summary>
    Task<ResultadoTransmissaoNfe> TransmitirAsync(Emitente emitente, NotaNfe nota, string chave, int ambiente,
        CancellationToken ct = default);

    /// <summary>Solicita o cancelamento (evento) da NF-e à SEFAZ. Requer o protocolo de autorização.</summary>
    Task<ResultadoCancelamentoNfe> CancelarAsync(string chave, string protocolo, string justificativa,
        CancellationToken ct = default);
}

public sealed record ResultadoCancelamentoNfe(bool Ok, int CStat, string Motivo, string Protocolo);
