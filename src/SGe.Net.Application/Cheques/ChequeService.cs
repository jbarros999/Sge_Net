using SGe.Net.Application.Common;
using SGe.Net.Domain.Cheques;
using SGe.Net.Domain.Common;

namespace SGe.Net.Application.Cheques;

/// <summary>Use cases do Controle de Cheques (arq_cheques — lifecycle por status, rotina 75).</summary>
public sealed class ChequeService(IChequeRepository repositorio)
{
    public Task<PagedResult<ChequeListItem>> ListarAsync(ChequeFiltro filtro, CancellationToken ct = default) =>
        repositorio.ListarAsync(filtro, ct);

    public Task<ChequeDetalhe?> ObterAsync(int id, CancellationToken ct = default) => repositorio.ObterAsync(id, ct);

    public async Task<ChequeDetalhe> CriarAsync(ChequeDetalhe dto, CancellationToken ct = default)
    {
        Validar(dto);
        int idStatusLiquidado = await repositorio.ObterStatusLiquidadoIdAsync(ct);
        if (dto.IdStatus == ChequeDetalhe.StatusDescontado || (idStatusLiquidado > 0 && dto.IdStatus == idStatusLiquidado))
            throw Erro("Use a ação de liquidação em lote para marcar um cheque como Liquidado.");
        int id = await repositorio.CriarAsync(dto, ct);
        return (await repositorio.ObterAsync(id, ct))!;
    }

    public async Task<ChequeDetalhe?> AtualizarAsync(int id, ChequeDetalhe dto, CancellationToken ct = default)
    {
        Validar(dto);
        ChequeDetalhe? atual = await repositorio.ObterAsync(id, ct);
        if (atual is null) return null;
        int idStatusLiquidado = await repositorio.ObterStatusLiquidadoIdAsync(ct);
        if (atual.IdStatus != dto.IdStatus
            && (atual.IdStatus == ChequeDetalhe.StatusDescontado || dto.IdStatus == ChequeDetalhe.StatusDescontado
                || (idStatusLiquidado > 0 && (atual.IdStatus == idStatusLiquidado || dto.IdStatus == idStatusLiquidado))))
            throw Erro("O status Liquidado só pode ser aplicado ou revertido pela rotina de liquidação.");

        bool ok = await repositorio.AtualizarAsync(id, dto, ct);
        return ok ? await repositorio.ObterAsync(id, ct) : null;
    }

    public async Task LiquidarLoteAsync(IReadOnlyList<int>? ids, long dataCompensacao, CancellationToken ct = default)
    {
        var erros = new List<string>();
        var idsValidos = ids?.Distinct().ToArray() ?? [];
        if (idsValidos.Length == 0) erros.Add("Selecione ao menos um cheque.");
        if (idsValidos.Length > 500) erros.Add("Liquide no máximo 500 cheques por lote.");
        if (idsValidos.Any(id => id <= 0)) erros.Add("A seleção contém um cheque inválido.");

        long agora = DateTimeOffset.Now.ToUnixTimeSeconds();
        if (dataCompensacao <= 0) erros.Add("Informe a data de compensação.");
        else if (dataCompensacao > agora + 86400) erros.Add("A data de compensação não pode ser futura.");

        if (erros.Count > 0) throw new ValidacaoException(erros);

        int idStatusLiquidado = await repositorio.ObterStatusLiquidadoIdAsync(ct);
        if (idStatusLiquidado <= 0)
            throw Erro("Cadastre o status 'Liquidado' na rotina de Cheques antes de liquidar.");

        var falhas = await repositorio.LiquidarLoteAsync(
            new ChequeLiquidacaoInput(idsValidos, dataCompensacao, idStatusLiquidado), ct);
        if (falhas.Count > 0)
            throw new ValidacaoException(falhas.Select(f => $"Cheque #{f.Id}: {f.Erro}").ToList());
    }

    private static void Validar(ChequeDetalhe c)
    {
        var erros = new List<string>();
        if (string.IsNullOrWhiteSpace(c.Emitente) && string.IsNullOrWhiteSpace(c.NumeroCheque))
            erros.Add("Informe o número do cheque ou o emitente.");
        if (c.Valor <= 0)
            erros.Add("O valor do cheque deve ser maior que zero.");
        if (erros.Count > 0)
            throw new ValidacaoException(erros);
    }

    private static ValidacaoException Erro(string mensagem) => new([mensagem]);
}
