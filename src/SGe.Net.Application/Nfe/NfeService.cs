using SGe.Net.Application.Common;
using SGe.Net.Application.NotasFiscais;
using SGe.Net.Domain.Empresas;
using SGe.Net.Domain.Nfe;

namespace SGe.Net.Application.Nfe;

public sealed record NfeResultadoDto(
    bool Autorizada, int Numero, string ChaveAcesso, string Protocolo, int CStat, string Motivo, int Ambiente);

public sealed record NfeLoteRequest(IReadOnlyList<int> Ids);

public sealed record NfeLoteResultadoDto(int Id, bool Ok, IReadOnlyList<string> Erros);

/// <summary>
/// Use cases da NF-e: transmitir (gera chave + XML → provider → grava autorização), baixar o XML e
/// cancelar (evento + estorno da nota via <see cref="NotaFiscalService"/>). Idempotência básica por status.
/// </summary>
public sealed class NfeService(
    IEmpresaRepository empresas, INfeRepository nfe, INfeProvider provider,
    NotaFiscalService notasService, NfeOptions options, IDanfeGerador danfe)
{
    /// <summary>Gera o DANFE (PDF) da nota. Funciona antes ou depois da transmissão (sem chave = pré-visualização).</summary>
    public async Task<byte[]?> GerarDanfeAsync(int idNota, CancellationToken ct = default)
    {
        NotaNfe? nota = await nfe.ObterParaNfeAsync(idNota, ct);
        if (nota is null) return null;
        Emitente emit = await CarregarEmitenteAsync(ct);
        return danfe.Gerar(emit, nota, options.Ambiente);
    }

    public async Task<NfeResultadoDto> TransmitirAsync(int idNota, CancellationToken ct = default)
    {
        NotaNfe nota = await CarregarAsync(idNota, ct);
        if (nota.IdStatus == StatusNfe.Autorizada)
            throw Erro("NF-e já autorizada.");
        if (nota.IdStatus == StatusNfe.Cancelada)
            throw Erro("Nota cancelada — não pode ser transmitida.");

        Emitente emit = await CarregarEmitenteAsync(ct);

        int numero = await empresas.ProximoNumeroNotaAsync(options.IdEmpresa, ct);
        DateTime emissao = nota.DataEmissao > 0
            ? DateTimeOffset.FromUnixTimeSeconds(nota.DataEmissao).LocalDateTime : DateTime.Now;
        int cNF = Random.Shared.Next(0, 100_000_000);
        string chave = ChaveAcesso.Gerar(emit.CodUf, emissao, emit.Cnpj, 55, options.Serie, numero, 1, cNF);

        NotaNfe paraXml = nota with { Numero = numero, Serie = options.Serie.ToString(), ChaveAcesso = chave };
        ResultadoTransmissaoNfe r = await provider.TransmitirAsync(emit, paraXml, chave, options.Ambiente, ct);
        if (r.Autorizada)
            await nfe.DefinirAutorizadaAsync(idNota, numero, chave, r.Protocolo, r.Recibo, r.CStat, ct);

        return new NfeResultadoDto(r.Autorizada, numero, chave, r.Protocolo, r.CStat, r.Motivo, options.Ambiente);
    }

    public async Task<IReadOnlyList<NfeLoteResultadoDto>> TransmitirLoteAsync(
        IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        var resultados = new List<NfeLoteResultadoDto>();
        foreach (int id in ids.Distinct())
        {
            try
            {
                NfeResultadoDto resultado = await TransmitirAsync(id, ct);
                resultados.Add(new NfeLoteResultadoDto(id, resultado.Autorizada,
                    resultado.Autorizada ? [] : [resultado.Motivo]));
            }
            catch (ValidacaoException ex)
            {
                resultados.Add(new NfeLoteResultadoDto(id, false, ex.Erros.ToList()));
            }
        }
        return resultados;
    }

    public async Task<string?> ObterXmlAsync(int idNota, CancellationToken ct = default)
    {
        NotaNfe? nota = await nfe.ObterParaNfeAsync(idNota, ct);
        if (nota is null) return null;
        Emitente emit = await CarregarEmitenteAsync(ct);
        DateTime emissao = nota.DataEmissao > 0
            ? DateTimeOffset.FromUnixTimeSeconds(nota.DataEmissao).LocalDateTime : DateTime.Now;
        string chave = string.IsNullOrWhiteSpace(nota.ChaveAcesso)
            ? ChaveAcesso.Gerar(emit.CodUf, emissao, emit.Cnpj, 55, options.Serie,
                nota.Numero > 0 ? nota.Numero : emit.UltimaNota + 1, 1, Random.Shared.Next(0, 100_000_000))
            : nota.ChaveAcesso;
        return provider.GerarXml(emit, nota, chave, options.Ambiente);
    }

    public async Task<bool> CancelarNfeAsync(int idNota, string justificativa, CancellationToken ct = default)
    {
        string j = (justificativa ?? "").Trim();
        if (j.Length < 15)
            throw Erro("A justificativa de cancelamento deve ter ao menos 15 caracteres.");

        NotaNfe nota = await CarregarAsync(idNota, ct);
        if (nota.IdStatus == StatusNfe.Cancelada)
            throw Erro("Nota já cancelada.");

        ResultadoCancelamentoNfe r = await provider.CancelarAsync(nota.ChaveAcesso, nota.Protocolo, j, ct);
        bool ok = await notasService.CancelarAsync(idNota, ct); // status 55 + estorno financeiro/estoque
        if (ok)
            await nfe.RegistrarEventoCancelamentoAsync(idNota, j, r.Protocolo, ct);
        return ok;
    }

    private async Task<NotaNfe> CarregarAsync(int idNota, CancellationToken ct) =>
        await nfe.ObterParaNfeAsync(idNota, ct) ?? throw Erro("Nota não encontrada.");

    private async Task<Emitente> CarregarEmitenteAsync(CancellationToken ct)
    {
        Emitente? emit = await empresas.ObterEmitenteAsync(options.IdEmpresa, ct);
        if (emit is null)
            throw Erro($"Emitente (idEmpresa {options.IdEmpresa}) não configurado em cad_empresas.");
        if (emit.CodUf == 0 || string.IsNullOrWhiteSpace(emit.Cnpj))
            throw Erro("Emitente sem CNPJ/UF — configure o endereço do emitente.");
        return emit;
    }

    private static ValidacaoException Erro(string msg) => new([msg]);
}
