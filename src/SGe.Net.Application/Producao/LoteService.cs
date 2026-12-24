using SGe.Net.Application.Common;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Producao;

namespace SGe.Net.Application.Producao;

/// <summary>Use cases do Recebimento de Lote (entrada de matéria-prima dos produtores/meeiros).</summary>
public sealed class LoteService(ILoteRepository repositorio)
{
    public async Task<PagedResult<LoteResumoItemDto>> ListarResumoAsync(LoteFiltro filtro, CancellationToken ct = default)
    {
        PagedResult<LoteResumoItem> page = await repositorio.ListarResumoAsync(filtro, ct);
        var itens = page.Itens
            .Select(r => new LoteResumoItemDto(r.LoteNumero, r.QtdEntregas, r.ValorTotal, r.DataInicio, r.DataFim, r.QtdAbertos))
            .ToList();
        return new PagedResult<LoteResumoItemDto>(itens, page.Total, page.Pagina, page.Tamanho);
    }

    public async Task<PagedResult<LoteListItemDto>> ListarAsync(LoteFiltro filtro, CancellationToken ct = default)
    {
        PagedResult<LoteListItem> page = await repositorio.ListarAsync(filtro, ct);
        var itens = page.Itens
            .Select(l => new LoteListItemDto(l.Id, l.LoteNumero, l.Produtor, l.DataRecto, l.DataColheita,
                l.ValorTotal, l.StatusDescricao, l.Aberto))
            .ToList();
        return new PagedResult<LoteListItemDto>(itens, page.Total, page.Pagina, page.Tamanho);
    }

    public async Task<LoteDetalheDto?> ObterAsync(int id, CancellationToken ct = default)
    {
        LoteDetalhe? l = await repositorio.ObterAsync(id, ct);
        return l is null ? null : Mapear(l);
    }

    public async Task<LoteDetalheDto> CriarAsync(LoteInputDto dto, CancellationToken ct = default)
    {
        Validar(dto);
        int id = await repositorio.CriarAsync(ParaGravacao(dto), ct);
        return (await ObterAsync(id, ct))!;
    }

    public async Task<LoteDetalheDto?> AtualizarAsync(int id, LoteInputDto dto, CancellationToken ct = default)
    {
        Validar(dto);
        bool ok = await repositorio.AtualizarAsync(id, ParaGravacao(dto), ct);
        return ok ? await ObterAsync(id, ct) : null;
    }

    public Task<bool> CancelarAsync(int id, CancellationToken ct = default) => repositorio.CancelarAsync(id, ct);

    private static void Validar(LoteInputDto d)
    {
        var erros = new List<string>();
        if (d.IdCorrentista <= 0)
            erros.Add("Selecione o produtor/fornecedor do lote.");
        if (d.LoteNumero <= 0)
            erros.Add("Informe o número do lote.");
        // Nº de lote NÃO é único: um mesmo número agrupa várias entregas (produtor/produto) — fiel ao legado.

        var itens = d.Itens ?? [];
        if (itens.Count == 0)
            erros.Add("Inclua ao menos um item recebido.");
        if (itens.Any(i => i.IdProduto <= 0))
            erros.Add("Há item sem produto selecionado.");
        if (itens.Any(i => i.QtdeRecebida <= 0))
            erros.Add("A quantidade recebida de cada item deve ser maior que zero.");

        if (erros.Count > 0)
            throw new ValidacaoException(erros);
    }

    private static LoteGravacao ParaGravacao(LoteInputDto d) => new()
    {
        IdCorrentista = d.IdCorrentista,
        LoteNumero = d.LoteNumero,
        DataRecto = d.DataRecto,
        DataColheita = d.DataColheita,
        ValorPerdas = d.ValorPerdas,
        Observacao = d.Observacao ?? "",
        Itens = (d.Itens ?? []).Select(i => new ItemLote
        {
            IdProduto = i.IdProduto,
            IdUnidade = i.IdUnidade,
            QtdeRecebida = i.QtdeRecebida,
            PesoRecebido = i.PesoRecebido,
            ValorUnitario = i.ValorUnitario,
            ValorTotal = i.ValorTotal,
            QtdePerda = i.QtdePerda,
            PesoPerda = i.PesoPerda,
        }).ToList(),
    };

    private static LoteDetalheDto Mapear(LoteDetalhe l) => new(
        l.Id, l.IdCorrentista, l.Produtor, l.IdStatus, l.LoteNumero,
        l.DataRecto, l.DataColheita, l.DataBaixa, l.ValorTotal, l.ValorPerdas, l.Observacao,
        l.Itens.Select(i => new ItemLoteDto(i.IdProduto, i.IdUnidade, i.QtdeRecebida, i.PesoRecebido,
            i.ValorUnitario, i.ValorTotal, i.QtdePerda, i.PesoPerda, i.CodigoProduto, i.Produto, i.MateriaPrima)).ToList());
}
