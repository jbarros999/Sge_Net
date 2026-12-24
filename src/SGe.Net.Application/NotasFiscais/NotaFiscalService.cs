using SGe.Net.Application.Common;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Estoque;
using SGe.Net.Domain.Financeiro;
using SGe.Net.Domain.NotasFiscais;

namespace SGe.Net.Application.NotasFiscais;

public sealed record NotaListItemDto(
    int Id, int Numero, int IdCorrentista, string CorrentistaNome, long DataEmissao, decimal TotalNota,
    string StatusDescricao, bool Cancelada, bool Autorizada);

public sealed record NotaItemDto(
    string Codigo, string Descricao, string Unidade, decimal Quantidade, decimal PrecoUnitario, decimal Desconto,
    decimal TotalProduto, decimal IcmsValor, decimal IcmsValorSt, decimal IpiValor, decimal PisValor, decimal CofinsValor);

public sealed record NotaDto(
    int Id, int Numero, int IdPedido, int IdCorrentista, string CorrentistaNome, int IdStatus, string StatusDescricao,
    long DataEmissao, string Cfop, string Natureza, string Modelo, string Serie, string ClienteNome, string ClienteCnpjCpf,
    decimal TotalProduto, decimal TotalNota, decimal IcmsBase, decimal IcmsValor, decimal IcmsBaseSt, decimal IcmsValorSt,
    decimal IcmsIsento, decimal IcmsOutros, decimal IpiValor, decimal Pis, decimal Cofins, bool Cancelada,
    string ChaveAcesso, string Protocolo, bool Autorizada,
    IReadOnlyList<NotaItemDto> Itens);

/// <summary>
/// Use cases da Nota Fiscal (consulta + cancelamento). Cancelar reverte o financeiro (título Cancelado)
/// e o estoque (estorno) do pedido — coordena os 3 repositórios.
/// </summary>
public sealed class NotaFiscalService(INotaFiscalRepository notas, IContaRepository contas, IEstoqueRepository estoque)
{
    public async Task<PagedResult<NotaListItemDto>> ListarAsync(NotaFiltro filtro, CancellationToken ct = default)
    {
        PagedResult<NotaListItem> page = await notas.ListarAsync(filtro, ct);
        var itens = page.Itens
            .Select(n => new NotaListItemDto(n.Id, n.Numero, n.IdCorrentista, n.CorrentistaNome, n.DataEmissao, n.TotalNota, n.StatusDescricao, n.Cancelada, n.Autorizada))
            .ToList();
        return new PagedResult<NotaListItemDto>(itens, page.Total, page.Pagina, page.Tamanho);
    }

    public async Task<NotaDto?> ObterAsync(int id, CancellationToken ct = default)
    {
        Nota? n = await notas.ObterAsync(id, ct);
        return n is null ? null : Mapear(n);
    }

    /// <summary>Cancela a nota + estorna financeiro e estoque do pedido.</summary>
    public async Task<bool> CancelarAsync(int idNota, CancellationToken ct = default)
    {
        int? idPedido = await notas.CancelarAsync(idNota, ct);
        if (idPedido is null) return false;
        await contas.CancelarDoPedidoAsync(idPedido.Value, ct);
        await estoque.EstornarPedidoAsync(idPedido.Value, ct);
        return true;
    }

    /// <summary>Emite uma nota referenciada (Complementar/Ajuste/Devolução) a partir da original.
    /// Devolução reverte estoque + estorna o financeiro; complementar/ajuste exigem valor. Retorna o id da nova nota.</summary>
    public async Task<int?> GerarReferenciadaAsync(int idOriginal, string? tipo, decimal valor, string? cfop, string? observacao, CancellationToken ct = default)
    {
        TipoNotaRef t = (tipo?.Trim().ToLowerInvariant()) switch
        {
            "complementar" => TipoNotaRef.Complementar,
            "ajuste" => TipoNotaRef.Ajuste,
            "devolucao" or "devolução" => TipoNotaRef.Devolucao,
            _ => throw new ValidacaoException(new[] { "Tipo inválido (use complementar, ajuste ou devolucao)." }),
        };
        if (idOriginal <= 0) throw new ValidacaoException(new[] { "Nota original inválida." });
        if (t != TipoNotaRef.Devolucao && valor <= 0)
            throw new ValidacaoException(new[] { "Informe o valor da nota (complementar/ajuste)." });
        return await notas.GerarReferenciadaAsync(new NotaReferenciadaInput(idOriginal, t, valor, cfop ?? "", observacao ?? ""), ct);
    }

    private static NotaDto Mapear(Nota n) => new(
        n.Id, n.Numero, n.IdPedido, n.IdCorrentista, n.CorrentistaNome, n.IdStatus, n.StatusDescricao, n.DataEmissao,
        n.Cfop, n.Natureza, n.Modelo, n.Serie, n.ClienteNome, n.ClienteCnpjCpf, n.TotalProduto, n.TotalNota,
        n.IcmsBase, n.IcmsValor, n.IcmsBaseSt, n.IcmsValorSt, n.IcmsIsento, n.IcmsOutros, n.IpiValor, n.Pis, n.Cofins,
        n.Cancelada, n.ChaveAcesso, n.Protocolo, n.Autorizada,
        n.Itens.Select(i => new NotaItemDto(i.Codigo, i.Descricao, i.Unidade, i.Quantidade, i.PrecoUnitario, i.Desconto,
            i.TotalProduto, i.IcmsValor, i.IcmsValorSt, i.IpiValor, i.PisValor, i.CofinsValor)).ToList());
}
