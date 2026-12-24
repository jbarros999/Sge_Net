using SGe.Net.Application.Common;
using SGe.Net.Domain.Contabil;

namespace SGe.Net.Application.Contabil;

/// <summary>Razonete contábil: lista os lançamentos de uma conta no período com saldo corrente.</summary>
public sealed class ContabilService(IContabilRepository repositorio)
{
    public async Task<Razonete> RazoneteAsync(int idConta, long dataInicio, long dataFim, CancellationToken ct = default)
    {
        var erros = new List<string>();
        if (idConta <= 0) erros.Add("Selecione a conta contábil.");
        if (dataInicio <= 0 || dataFim <= 0) erros.Add("Informe o período (início e fim).");
        if (dataInicio > 0 && dataFim > 0 && dataFim < dataInicio) erros.Add("A data final não pode ser anterior à inicial.");
        if (erros.Count > 0) throw new ValidacaoException(erros);

        Razonete? r = await repositorio.RazoneteAsync(new RazoneteFiltro(idConta, dataInicio, dataFim), ct);
        if (r is null) throw new ValidacaoException(new[] { "Conta contábil não encontrada." });
        return r;
    }

    public Task<IReadOnlyList<LanctoContabil>> ListarLanctosAsync(long dataInicio, long dataFim, int idConta, CancellationToken ct = default)
    {
        if (dataInicio <= 0 || dataFim <= 0) throw new ValidacaoException(new[] { "Informe o período (início e fim)." });
        return repositorio.ListarLanctosAsync(new LanctoFiltro(dataInicio, dataFim, idConta), ct);
    }

    /// <summary>Cria um lançamento manual (partida dobrada simples). Valida contas/natureza analítica/valor/data.</summary>
    public async Task<int> CriarLanctoAsync(LanctoInput input, CancellationToken ct = default)
    {
        var erros = new List<string>();
        if (input.IdContaDeb <= 0) erros.Add("Selecione a conta de débito.");
        if (input.IdContaCred <= 0) erros.Add("Selecione a conta de crédito.");
        if (input.IdContaDeb > 0 && input.IdContaDeb == input.IdContaCred) erros.Add("A conta de débito não pode ser igual à de crédito.");
        if (input.Valor <= 0) erros.Add("O valor do lançamento deve ser maior que zero.");
        if (input.DataLancto <= 0) erros.Add("Informe a data do lançamento.");
        if (erros.Count > 0) throw new ValidacaoException(erros);

        var naturezas = await repositorio.ObterNaturezasContasAsync([input.IdContaDeb, input.IdContaCred], ct);
        if (!naturezas.TryGetValue(input.IdContaDeb, out int natDeb))
            erros.Add("Conta de débito não encontrada.");
        else if (natDeb != 2)
            erros.Add("A conta de débito deve ser analítica.");

        if (!naturezas.TryGetValue(input.IdContaCred, out int natCred))
            erros.Add("Conta de crédito não encontrada.");
        else if (natCred != 2)
            erros.Add("A conta de crédito deve ser analítica.");

        if (erros.Count > 0) throw new ValidacaoException(erros);
        return await repositorio.CriarLanctoAsync(input, ct);
    }

    public Task<bool> ExcluirLanctoAsync(int idLancto, CancellationToken ct = default) =>
        repositorio.ExcluirLanctoAsync(idLancto, ct);

    public Task<IReadOnlyList<BalanceteLinha>> BalanceteAsync(long dataInicio, long dataFim, CancellationToken ct = default)
    {
        if (dataInicio <= 0 || dataFim <= 0) throw new ValidacaoException(new[] { "Informe o período (início e fim)." });
        if (dataFim < dataInicio) throw new ValidacaoException(new[] { "A data final não pode ser anterior à inicial." });
        return repositorio.BalanceteAsync(dataInicio, dataFim, ct);
    }

    public Task<IReadOnlyList<PlanoContaNo>> PlanoHierarquicoAsync(long dataAte, CancellationToken ct = default) =>
        repositorio.PlanoHierarquicoAsync(dataAte > 0 ? dataAte : DateTimeOffset.Now.ToUnixTimeSeconds(), ct);
}
