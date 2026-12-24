using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.NotasFiscais;

/// <summary>
/// Nota Fiscal persistida (arq_notasfiscais) — gerada a partir do pedido no Confirmar. Distinto do
/// agregado de cálculo <see cref="NotaFiscal"/> (que só calcula impostos). Aqui é o documento gravado.
/// </summary>
public sealed record NotaListItem
{
    public int Id { get; init; }
    public int Numero { get; init; }
    public int IdCorrentista { get; init; }
    public string CorrentistaNome { get; init; } = "";
    public long DataEmissao { get; init; }
    public decimal TotalNota { get; init; }
    public string StatusDescricao { get; init; } = "";
    public bool Cancelada { get; init; }
    public bool Autorizada { get; init; }
}

public sealed record NotaItem
{
    public string Codigo { get; init; } = "";
    public string Descricao { get; init; } = "";
    public string Unidade { get; init; } = "";
    public decimal Quantidade { get; init; }
    public decimal PrecoUnitario { get; init; }
    public decimal Desconto { get; init; }
    public decimal TotalProduto { get; init; }
    public decimal IcmsValor { get; init; }
    public decimal IcmsValorSt { get; init; }
    public decimal IpiValor { get; init; }
    public decimal PisValor { get; init; }
    public decimal CofinsValor { get; init; }
}

public sealed record Nota
{
    public int Id { get; init; }
    public int Numero { get; init; }
    public int IdPedido { get; init; }
    public int IdCorrentista { get; init; }
    public string CorrentistaNome { get; init; } = "";
    public int IdStatus { get; init; }
    public string StatusDescricao { get; init; } = "";
    public long DataEmissao { get; init; }
    public string Cfop { get; init; } = "";
    public string Natureza { get; init; } = "";
    public string Modelo { get; init; } = "";
    public string Serie { get; init; } = "";
    public string ClienteNome { get; init; } = "";
    public string ClienteCnpjCpf { get; init; } = "";
    public decimal TotalProduto { get; init; }
    public decimal TotalNota { get; init; }
    public decimal IcmsBase { get; init; }
    public decimal IcmsValor { get; init; }
    public decimal IcmsBaseSt { get; init; }
    public decimal IcmsValorSt { get; init; }
    public decimal IcmsIsento { get; init; }
    public decimal IcmsOutros { get; init; }
    public decimal IpiValor { get; init; }
    public decimal Pis { get; init; }
    public decimal Cofins { get; init; }
    public bool Cancelada { get; init; }
    /// <summary>Chave de acesso da NF-e (44 díg) — vazia enquanto não transmitida.</summary>
    public string ChaveAcesso { get; init; } = "";
    /// <summary>Protocolo de autorização (último retorno SEFAZ) — vazio se não autorizada.</summary>
    public string Protocolo { get; init; } = "";
    /// <summary>NF-e autorizada (idStatus = 211).</summary>
    public bool Autorizada { get; init; }
    public IReadOnlyList<NotaItem> Itens { get; init; } = [];
}

public sealed record NotaFiltro(
    string? Termo = null, string OrdenarPor = "emissao", bool Descendente = true,
    int Pagina = 1, int Tamanho = 50, IReadOnlyDictionary<string, string>? Filtros = null);

public interface INotaFiscalRepository
{
    Task<PagedResult<NotaListItem>> ListarAsync(NotaFiltro filtro, CancellationToken ct = default);
    Task<Nota?> ObterAsync(int id, CancellationToken ct = default);
    /// <summary>True se já existe nota do pedido (idempotência).</summary>
    Task<bool> ExisteDoPedidoAsync(int idPedido, CancellationToken ct = default);
    /// <summary>EXCLUI a(s) nota(s) do pedido (cabeçalho + itens + histórico) — ao reabrir um pedido
    /// Confirmado, p/ o re-confirmar gerar do zero.</summary>
    Task ExcluirDoPedidoAsync(int idPedido, CancellationToken ct = default);
    /// <summary>Gera a nota (snapshot do pedido) + itens. Retorna o número (idNFe) atribuído.</summary>
    Task<int> GerarDoPedidoAsync(int idPedido, CancellationToken ct = default);
    /// <summary>Cancela a nota (status Cancelada). Retorna o idPedido (p/ estornar financeiro/estoque) ou null.</summary>
    Task<int?> CancelarAsync(int idNota, CancellationToken ct = default);

    /// <summary>Gera uma nota REFERENCIADA (Complementar/Ajuste/Devolução) a partir de uma nota original.
    /// Devolução reverte estoque + estorna o financeiro da venda; Complementar/Ajuste são só documento
    /// (sem estoque). Retorna o id da nota nova. Null se a original não existe.</summary>
    Task<int?> GerarReferenciadaAsync(NotaReferenciadaInput input, CancellationToken ct = default);

    public const int StatusAtiva = 53;
    public const int StatusCancelada = 55;
}

/// <summary>Finalidade da nota referenciada (espelha finNFe da NF-e: 2/3/4).</summary>
public enum TipoNotaRef { Complementar, Ajuste, Devolucao }

/// <summary>Dados p/ emitir uma nota referenciada a partir de uma nota original.</summary>
public sealed record NotaReferenciadaInput(
    int IdOriginal, TipoNotaRef Tipo, decimal Valor, string Cfop, string Observacao);
