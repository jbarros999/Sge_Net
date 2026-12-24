using SGe.Net.Application.Common;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Producao;

namespace SGe.Net.Application.Producao;

/// <summary>Use cases do cadastro de Composição (BOM/receita: produto acabado = matérias-primas × peso).</summary>
public sealed class ComposicaoService(IComposicaoRepository repositorio)
{
    public async Task<PagedResult<ComposicaoListItemDto>> ListarAsync(ComposicaoFiltro filtro, CancellationToken ct = default)
    {
        PagedResult<ComposicaoListItem> page = await repositorio.ListarAsync(filtro, ct);
        var itens = page.Itens
            .Select(c => new ComposicaoListItemDto(c.Id, c.IdProduto, c.CodigoProduto, c.Produto, c.QtdItens))
            .ToList();
        return new PagedResult<ComposicaoListItemDto>(itens, page.Total, page.Pagina, page.Tamanho);
    }

    public async Task<ComposicaoDetalheDto?> ObterAsync(int id, CancellationToken ct = default)
    {
        ComposicaoDetalhe? c = await repositorio.ObterAsync(id, ct);
        return c is null ? null : Mapear(c);
    }

    public async Task<ComposicaoDetalheDto> CriarAsync(ComposicaoInputDto dto, CancellationToken ct = default)
    {
        await ValidarAsync(dto, null, ct);
        int id = await repositorio.CriarAsync(ParaGravacao(dto), ct);
        return (await ObterAsync(id, ct))!;
    }

    public async Task<ComposicaoDetalheDto?> AtualizarAsync(int id, ComposicaoInputDto dto, CancellationToken ct = default)
    {
        await ValidarAsync(dto, id, ct);
        bool ok = await repositorio.AtualizarAsync(id, ParaGravacao(dto), ct);
        return ok ? await ObterAsync(id, ct) : null;
    }

    public Task<bool> ExcluirAsync(int id, CancellationToken ct = default) => repositorio.ExcluirAsync(id, ct);

    private async Task ValidarAsync(ComposicaoInputDto d, int? id, CancellationToken ct)
    {
        var erros = new List<string>();
        if (d.IdProduto <= 0)
            erros.Add("Selecione o produto acabado da composição.");
        else if (await repositorio.ProdutoJaTemComposicaoAsync(d.IdProduto, id, ct))
            erros.Add("Já existe uma composição para este produto.");

        var itens = d.Itens ?? [];
        if (itens.Any(i => i.IdProduto <= 0))
            erros.Add("Há item sem produto selecionado.");
        if (itens.Any(i => i.Peso <= 0))
            erros.Add("O peso de cada item deve ser maior que zero.");
        if (itens.Select(i => i.IdProduto).Distinct().Count() != itens.Count)
            erros.Add("Há produto repetido nos itens da composição.");

        if (erros.Count > 0)
            throw new ValidacaoException(erros);
    }

    private static ComposicaoGravacao ParaGravacao(ComposicaoInputDto d) => new()
    {
        IdProduto = d.IdProduto,
        Itens = (d.Itens ?? []).Select(i => new ItemComposicao { IdProduto = i.IdProduto, Peso = i.Peso }).ToList(),
    };

    private static ComposicaoDetalheDto Mapear(ComposicaoDetalhe c) => new(
        c.Id, c.IdProduto, c.CodigoProduto, c.Produto,
        c.Itens.Select(i => new ItemComposicaoDto(i.IdProduto, i.Peso, i.CodigoProduto, i.Produto, i.MateriaPrima)).ToList());
}
