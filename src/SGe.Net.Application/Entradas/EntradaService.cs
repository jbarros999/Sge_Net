using SGe.Net.Application.Common;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Entradas;

namespace SGe.Net.Application.Entradas;

/// <summary>Use cases da NF de Fornecedor (entrada de compra — arq_entradas; Confirmar dá entrada no estoque).</summary>
public sealed class EntradaService(IEntradaRepository repositorio)
{
    public Task<PagedResult<EntradaListItem>> ListarAsync(EntradaFiltro filtro, CancellationToken ct = default) =>
        repositorio.ListarAsync(filtro, ct);

    public Task<EntradaDetalhe?> ObterAsync(int id, CancellationToken ct = default) => repositorio.ObterAsync(id, ct);

    public async Task<EntradaDetalhe> CriarAsync(EntradaGravacao dto, CancellationToken ct = default)
    {
        Validar(dto);
        int id = await repositorio.CriarAsync(dto, ct);
        return (await repositorio.ObterAsync(id, ct))!;
    }

    public async Task<EntradaDetalhe?> AtualizarAsync(int id, EntradaGravacao dto, CancellationToken ct = default)
    {
        Validar(dto);
        bool ok = await repositorio.AtualizarAsync(id, dto, ct);
        return ok ? await repositorio.ObterAsync(id, ct) : null;
    }

    public Task<bool> CancelarAsync(int id, CancellationToken ct = default) => repositorio.CancelarAsync(id, ct);

    public async Task<EntradaDetalhe?> ConfirmarAsync(int id, CancellationToken ct = default)
    {
        bool ok = await repositorio.ConfirmarAsync(id, ct);
        return ok ? await repositorio.ObterAsync(id, ct) : null;
    }

    private static void Validar(EntradaGravacao e)
    {
        var erros = new List<string>();
        if (e.IdFornecedor <= 0)
            erros.Add("Selecione o fornecedor.");
        var itens = (e.Itens ?? []).Where(i => i.Quantidade > 0).ToList();
        if (itens.Count == 0)
            erros.Add("Inclua ao menos um item com quantidade.");
        if (itens.Any(i => i.IdProduto <= 0))
            erros.Add("Há item sem produto selecionado.");
        if (erros.Count > 0)
            throw new ValidacaoException(erros);
    }
}
