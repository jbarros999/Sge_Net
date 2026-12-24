using SGe.Net.Application.Common;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Precos;

namespace SGe.Net.Application.Precos;

/// <summary>Use cases do cadastro de Tabela de Preço (preços por produto derivados de custo × margem).</summary>
public sealed class TabelaPrecoService(ITabelaPrecoRepository repositorio)
{
    public async Task<PagedResult<TabelaPrecoListItemDto>> ListarAsync(TabelaPrecoFiltro filtro, CancellationToken ct = default)
    {
        PagedResult<TabelaPrecoListItem> page = await repositorio.ListarAsync(filtro, ct);
        var itens = page.Itens
            .Select(t => new TabelaPrecoListItemDto(t.Id, t.Codigo, t.Descricao, t.MargemVenda, t.QtdItens, t.StatusDescricao, t.Ativo))
            .ToList();
        return new PagedResult<TabelaPrecoListItemDto>(itens, page.Total, page.Pagina, page.Tamanho);
    }

    public async Task<TabelaPrecoDetalheDto?> ObterAsync(int id, CancellationToken ct = default)
    {
        TabelaPrecoDetalhe? t = await repositorio.ObterAsync(id, ct);
        return t is null ? null : Mapear(t);
    }

    public async Task<TabelaPrecoDetalheDto> CriarAsync(TabelaPrecoInputDto dto, CancellationToken ct = default)
    {
        await ValidarAsync(dto, null, ct);
        int id = await repositorio.CriarAsync(ParaGravacao(dto), ct);
        return (await ObterAsync(id, ct))!;
    }

    public async Task<TabelaPrecoDetalheDto?> AtualizarAsync(int id, TabelaPrecoInputDto dto, CancellationToken ct = default)
    {
        await ValidarAsync(dto, id, ct);
        bool ok = await repositorio.AtualizarAsync(id, ParaGravacao(dto), ct);
        return ok ? await ObterAsync(id, ct) : null;
    }

    public Task<bool> InativarAsync(int id, CancellationToken ct = default) => repositorio.InativarAsync(id, ct);

    /// <summary>Produtos de uma categoria como itens-base p/ a ficha (CustoMedio/PrecoVenda do produto).</summary>
    public async Task<IReadOnlyList<ItemPrecoDto>> ProdutosDaCategoriaAsync(int idCategoria, CancellationToken ct = default)
    {
        IReadOnlyList<ItemPreco> itens = await repositorio.ProdutosDaCategoriaAsync(idCategoria, ct);
        return itens.Select(i => new ItemPrecoDto(i.IdProduto, i.PrecoVenda, i.PrecoMinimo, i.PrecoMaximo,
            i.CustoMedio, i.CodigoProduto, i.Produto)).ToList();
    }

    private async Task ValidarAsync(TabelaPrecoInputDto d, int? id, CancellationToken ct)
    {
        var erros = new List<string>();
        if (string.IsNullOrWhiteSpace(d.Descricao))
            erros.Add("A descrição da tabela é obrigatória.");
        if (!string.IsNullOrWhiteSpace(d.Codigo) && await repositorio.CodigoExisteAsync(d.Codigo.Trim(), id, ct))
            erros.Add("Já existe uma tabela de preço com esse código.");
        if ((d.Itens ?? []).Any(i => i.IdProduto <= 0))
            erros.Add("Há item sem produto selecionado.");
        if (erros.Count > 0)
            throw new ValidacaoException(erros);
    }

    private static TabelaPrecoGravacao ParaGravacao(TabelaPrecoInputDto d) => new()
    {
        Codigo = d.Codigo,
        Descricao = d.Descricao,
        IdCategoria = d.IdCategoria,
        MargemVenda = d.MargemVenda,
        MargemMinima = d.MargemMinima,
        MargemMaxima = d.MargemMaxima,
        Itens = (d.Itens ?? []).Select(i => new ItemPreco
        {
            IdProduto = i.IdProduto,
            PrecoVenda = i.PrecoVenda,
            PrecoMinimo = i.PrecoMinimo,
            PrecoMaximo = i.PrecoMaximo,
            CustoMedio = i.CustoMedio,
        }).ToList(),
    };

    private static TabelaPrecoDetalheDto Mapear(TabelaPrecoDetalhe t) => new(
        t.Id, t.Codigo, t.Descricao, t.IdCategoria, t.MargemVenda, t.MargemMinima, t.MargemMaxima, t.IdStatus,
        t.Itens.Select(i => new ItemPrecoDto(i.IdProduto, i.PrecoVenda, i.PrecoMinimo, i.PrecoMaximo, i.CustoMedio,
            i.CodigoProduto, i.Produto)).ToList());
}
