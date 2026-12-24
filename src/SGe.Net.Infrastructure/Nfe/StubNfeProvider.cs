using SGe.Net.Application.Nfe;
using SGe.Net.Domain.Empresas;
using SGe.Net.Domain.Nfe;

namespace SGe.Net.Infrastructure.Nfe;

/// <summary>
/// Provedor de homologação simulado: gera o XML (via <see cref="GeradorXmlNfe"/>) e devolve uma
/// autorização fictícia (cStat 100) com protocolo/recibo de 15 dígitos. Não assina nem fala com a SEFAZ
/// — substituível por um adapter real (OpenAC.Net.NFe + certificado A1) que implemente <see cref="INfeProvider"/>.
/// </summary>
public sealed class StubNfeProvider : INfeProvider
{
    // XML no leiaute oficial via Zeus (mesmo gerador do provider real), só sem assinar/transmitir.
    public string GerarXml(Emitente emitente, NotaNfe nota, string chave, int ambiente) =>
        ZeusNfeBuilder.GerarXml(emitente, nota, chave, ambiente);

    public Task<ResultadoTransmissaoNfe> TransmitirAsync(Emitente emitente, NotaNfe nota, string chave, int ambiente,
        CancellationToken ct = default)
    {
        string xml = GerarXml(emitente, nota, chave, ambiente);
        var resultado = new ResultadoTransmissaoNfe(
            Autorizada: true, CStat: 100,
            Motivo: "Autorizado o uso da NF-e (homologação/stub)",
            Protocolo: Protocolo(ambiente), Recibo: Protocolo(ambiente), Xml: xml);
        return Task.FromResult(resultado);
    }

    public Task<ResultadoCancelamentoNfe> CancelarAsync(string chave, string protocolo, string justificativa,
        CancellationToken ct = default) =>
        Task.FromResult(new ResultadoCancelamentoNfe(
            Ok: true, CStat: 135,
            Motivo: "Evento registrado e vinculado à NF-e (homologação/stub)",
            Protocolo: Protocolo(2)));

    // Protocolo SEFAZ tem 15 dígitos: aqui 1 (ambiente) + 14 (carimbo de tempo) = 15.
    private static string Protocolo(int ambiente) => $"{ambiente}{DateTime.Now:yyMMddHHmmssff}";
}
