using SGe.Net.Application.Common;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Produtos;

namespace SGe.Net.Application.Produtos;

/// <summary>Use cases de produtos: consulta, detalhe e escrita (criar/alterar/inativar).</summary>
public sealed class ProdutoService(IProdutoRepository repositorio)
{
    public async Task<PagedResult<ProdutoListItemDto>> ListarAsync(ProdutoFiltro filtro, CancellationToken ct = default)
    {
        PagedResult<Produto> page = await repositorio.ListarAsync(filtro, ct);

        var itens = page.Itens.Select(p => new ProdutoListItemDto(
            p.Id, p.Codigo, p.DescricaoEstoque, p.PrecoVenda, p.QuantidadeEstoque, p.IdSituacaoTributaria, p.StatusDescricao, p.EhMateriaPrima, p.EhProdutoAcabado)).ToList();

        return new PagedResult<ProdutoListItemDto>(itens, page.Total, page.Pagina, page.Tamanho);
    }

    public async Task<ProdutoDto?> ObterAsync(int id, CancellationToken ct = default)
    {
        Produto? p = await repositorio.ObterPorIdAsync(id, ct);
        return p is null ? null : Mapear(p);
    }

    /// <summary>Cria o produto (com estoque inicial e tabelas de preço) e devolve o detalhe gravado.</summary>
    public async Task<ProdutoDto> CriarAsync(ProdutoInputDto dto, CancellationToken ct = default)
    {
        ProdutoGravacao gravacao = ParaGravacao(dto);
        int id = await repositorio.CriarAsync(gravacao, ct);
        return (await ObterAsync(id, ct))!;
    }

    /// <summary>Atualiza o produto. Retorna o detalhe, ou null se o id não existe.</summary>
    public async Task<ProdutoDto?> AtualizarAsync(int id, ProdutoInputDto dto, CancellationToken ct = default)
    {
        ProdutoGravacao gravacao = ParaGravacao(dto);
        bool ok = await repositorio.AtualizarAsync(id, gravacao, ct);
        return ok ? await ObterAsync(id, ct) : null;
    }

    /// <summary>Inativa o produto (soft-delete). Retorna false se o id não existe.</summary>
    public Task<bool> InativarAsync(int id, CancellationToken ct = default) => repositorio.InativarAsync(id, ct);

    private static ProdutoGravacao ParaGravacao(ProdutoInputDto d)
    {
        Validar(d);
        return new ProdutoGravacao
        {
            Codigo = d.Codigo.Trim(),
            DescricaoEstoque = d.DescricaoEstoque.Trim(),
            DescricaoNotaFiscal = d.DescricaoNotaFiscal.Trim(),
            CodigoBarras = d.CodigoBarras.Trim(),
            CodigoFiscal = d.CodigoFiscal.Trim(),
            Ncm = d.Ncm.Trim(),
            Observacao = d.Observacao.Trim(),
            IdStatus = d.IdStatus > 0 ? d.IdStatus : ProdutoGravacao.StatusAtivo,
            IdCategoria = d.IdCategoria,
            IdSituacaoTributaria = d.IdSituacaoTributaria,
            IdUnidadeVolume = d.IdUnidadeVolume,
            IdUnidadeEmbalagem = d.IdUnidadeEmbalagem,
            IdFornecedor = d.IdFornecedor,
            IdSituacaoPis = d.IdSituacaoPis,
            IdSituacaoCofins = d.IdSituacaoCofins,
            IdSituacaoIpi = d.IdSituacaoIpi,
            IdModalidadeBcSt = d.IdModalidadeBcSt,
            PrecoCusto = d.PrecoCusto,
            CustoMedio = d.CustoMedio,
            Margem = d.Margem,
            MargemMinima = d.MargemMinima,
            MargemMaxima = d.MargemMaxima,
            PrecoVenda = d.PrecoVenda,
            PrecoMinimo = d.PrecoMinimo,
            PrecoMaximo = d.PrecoMaximo,
            EstoqueMinimo = d.EstoqueMinimo,
            EstoqueMaximo = d.EstoqueMaximo,
            EstoqueMedio = d.EstoqueMedio,
            IcmsAliquota = d.IcmsAliquota,
            IcmsIncidencia = d.IcmsIncidencia,
            IpiAliquota = d.IpiAliquota,
            IpiIncidencia = d.IpiIncidencia,
            MargemValorAgregado = d.MargemValorAgregado,
            AliquotaIcmsSt = d.AliquotaIcmsSt,
            PercentualReducaoSt = d.PercentualReducaoSt,
            ValorAgregado = d.ValorAgregado,
            IncidenciaPis = d.IncidenciaPis,
            AliquotaPis = d.AliquotaPis,
            IncidenciaCofins = d.IncidenciaCofins,
            AliquotaCofins = d.AliquotaCofins,
            QuantidadeEmbalagem = d.QuantidadeEmbalagem,
            QuantidadeVolume = d.QuantidadeVolume,
            PesoBruto = d.PesoBruto,
            PesoLiquido = d.PesoLiquido,
            Largura = d.Largura,
            Altura = d.Altura,
            Comprimento = d.Comprimento,
            EhMateriaPrima = d.EhMateriaPrima,
            EhProdutoAcabado = d.EhProdutoAcabado
        };
    }

    private static void Validar(ProdutoInputDto d)
    {
        var erros = new List<string>();
        if (string.IsNullOrWhiteSpace(d.DescricaoEstoque))
            erros.Add("A descrição de estoque é obrigatória.");
        if (d.IdSituacaoTributaria <= 0)
            erros.Add("A situação tributária é obrigatória.");
        if (erros.Count > 0)
            throw new ValidacaoException(erros);
    }

    private static ProdutoDto Mapear(Produto p) => new(
        p.Id, p.Codigo, p.DescricaoEstoque, p.DescricaoNotaFiscal, p.CodigoBarras,
        p.Ncm, p.CodigoFiscal, p.IdSituacaoTributaria,
        p.IdUnidadeVolume, p.IdUnidadeEmbalagem, p.IdCategoria, p.IdFornecedor, p.IdStatus,
        p.PrecoCusto, p.CustoMedio, p.PrecoVenda, p.PrecoMinimo, p.PrecoMaximo, p.Margem,
        p.QuantidadeEstoque, p.EstoqueMinimo, p.EstoqueMaximo,
        p.IcmsAliquota, p.IcmsIncidencia, p.IpiAliquota, p.IpiIncidencia,
        p.MargemValorAgregado, p.AliquotaIcmsSt, p.PercentualReducaoSt, p.EhMateriaPrima,p.EhProdutoAcabado);
}
