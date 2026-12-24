using SGe.Net.Application.Common;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Producao;

namespace SGe.Net.Application.Producao;

/// <summary>Use cases da Baixa de Produção (consome lotes de MP pela composição → gera o produto acabado).</summary>
public sealed class ProducaoService(IProducaoRepository repositorio)
{
    public async Task<PagedResult<ProducaoListItemDto>> ListarAsync(ProducaoFiltro filtro, CancellationToken ct = default)
    {
        PagedResult<ProducaoListItem> page = await repositorio.ListarAsync(filtro, ct);
        var itens = page.Itens
            .Select(o => new ProducaoListItemDto(o.Id, o.CodigoProduto, o.Produto, o.QuantPedida, o.QuantBaixa,
                o.Data, o.StatusDescricao, o.Produzido))
            .ToList();
        return new PagedResult<ProducaoListItemDto>(itens, page.Total, page.Pagina, page.Tamanho);
    }

    public async Task<ProducaoDetalheDto?> ObterAsync(int id, CancellationToken ct = default)
    {
        ProducaoDetalhe? o = await repositorio.ObterAsync(id, ct);
        return o is null ? null : Mapear(o);
    }

    public async Task<IReadOnlyList<LoteCandidatoDto>> LotesCandidatosAsync(int idProdutoPA, CancellationToken ct = default)
    {
        IReadOnlyList<LoteCandidato> lotes = await repositorio.ListarLotesCandidatosAsync(idProdutoPA, ct);
        return lotes.Select(l => new LoteCandidatoDto(l.IdLoteRecto, l.LoteNumero, l.DataColheita, l.IdProduto,
            l.CodigoProduto, l.Produto, l.Produtor, l.IdUnidade, l.PesoLote, l.SaldoUnidades, l.DisponivelKg, l.PesoItem)).ToList();
    }

    public async Task<ProducaoDetalheDto> BaixarAsync(ProducaoInputDto dto, CancellationToken ct = default)
    {
        Validar(dto);
        int id = await repositorio.BaixarAsync(ParaGravacao(dto), ct);
        return (await ObterAsync(id, ct))!;
    }

    /// <summary>Cancela a O.P. (status 222) com estorno do consumo dos lotes e do estoque do PA.
    /// Retorna false se não existe; lança ValidacaoException se já estava cancelada.</summary>
    public async Task<bool> CancelarAsync(int id, CancellationToken ct = default)
    {
        ProducaoDetalheDto? o = await ObterAsync(id, ct);
        if (o is null) return false;
        if (o.IdStatus == ProducaoGravacao.StatusCancelado)
            throw new ValidacaoException(new[] { "Esta ordem de produção já está cancelada." });
        return await repositorio.CancelarAsync(id, ct);
    }

    private static void Validar(ProducaoInputDto d)
    {
        var erros = new List<string>();
        if (d.IdProduto <= 0)
            erros.Add("Selecione o produto acabado a produzir.");
        if (d.QuantPedida <= 0)
            erros.Add("Informe a quantidade a produzir.");
        if (d.QuantBaixa <= 0)
            erros.Add("Informe a quantidade produzida (baixa).");

        var itens = (d.Itens ?? []).Where(i => i.QuantProduzida > 0).ToList();
        if (itens.Count == 0)
            erros.Add("Informe ao menos um lote consumido (com quantidade produzida).");
        if (itens.Any(i => i.QuantProduzida + i.QtdePerda > i.QuantDisponivel + 0.001m))
            erros.Add("Há lote com consumo (produzida + perda) acima do disponível.");

        if (erros.Count > 0)
            throw new ValidacaoException(erros);
    }

    private static ProducaoGravacao ParaGravacao(ProducaoInputDto d) => new()
    {
        IdProduto = d.IdProduto,
        QuantPedida = d.QuantPedida,
        QuantBaixa = d.QuantBaixa,
        Observacao = d.Observacao ?? "",
        Itens = (d.Itens ?? []).Where(i => i.QuantProduzida > 0).Select(i => new ItemProducao
        {
            IdLoteRecto = i.IdLoteRecto,
            IdProduto = i.IdProduto,
            IdUnidade = i.IdUnidade,
            QuantDisponivel = i.QuantDisponivel,
            QuantProduzida = i.QuantProduzida,
            PesoLote = i.PesoLote,
            QtdePerda = i.QtdePerda,
        }).ToList(),
    };

    private static ProducaoDetalheDto Mapear(ProducaoDetalhe o) => new(
        o.Id, o.IdProduto, o.CodigoProduto, o.Produto, o.IdStatus, o.QuantPedida, o.QuantBaixa,
        o.DataCadastro, o.DataBaixa, o.Observacao,
        o.Itens.Select(i => new ItemProducaoDto(i.IdLoteRecto, i.IdProduto, i.IdUnidade, i.QuantDisponivel,
            i.QuantProduzida, i.LoteNumero, i.Produto, i.Produtor)).ToList());
}
