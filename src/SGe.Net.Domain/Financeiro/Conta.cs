using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Financeiro;

/// <summary>Tipo de conta — Receber (venda) ou Pagar (compra). Mapeia o conjunto de tabelas arq_creceber*/arq_cpagar*.</summary>
public enum TipoConta { Receber, Pagar }

/// <summary>Linha da lista de contas (título). Init-props (Dapper coage tipos).</summary>
public sealed record ContaListItem
{
    public int Id { get; init; }
    public string Documento { get; init; } = "";
    public int IdPedido { get; init; }
    public int IdCorrentista { get; init; }
    public string CorrentistaNome { get; init; } = "";
    public decimal Valor { get; init; }
    public long DataVencimento { get; init; }
    public string StatusDescricao { get; init; } = "";
    public bool Pago { get; init; }
}

/// <summary>Baixa (pagamento) de uma parcela (arq_*itensparc).</summary>
public sealed record Baixa
{
    public int Id { get; init; }
    public int IdFormaPagto { get; init; }
    public int IdBanco { get; init; }
    public long DataPagto { get; init; }
    public decimal ValorPago { get; init; }
    public decimal Desconto { get; init; }
    public decimal Juros { get; init; }
    public decimal Devolucao { get; init; }
    /// <summary>Nº do cheque vinculado à baixa (vazio se a forma de pagamento não foi cheque).</summary>
    public string NumeroCheque { get; init; } = "";
}

/// <summary>Parcela da conta (arq_*itens) + suas baixas.</summary>
public sealed record ParcelaConta
{
    public int Id { get; init; }
    public int Parcela { get; init; }
    public long DataVencto { get; init; }
    public decimal ValorPagar { get; init; }
    public decimal ValorPendente { get; init; }
    public decimal ValorPago { get; init; }
    public bool Pago { get; init; }
    public int IdStatus { get; init; }
    public IReadOnlyList<Baixa> Baixas { get; init; } = [];
}

/// <summary>Título a receber/pagar (arq_creceber/arq_cpagar) + parcelas.</summary>
public sealed record Conta
{
    public int Id { get; init; }
    public int IdPedido { get; init; }
    public int IdCorrentista { get; init; }
    public string CorrentistaNome { get; init; } = "";
    public string Documento { get; init; } = "";
    public decimal Valor { get; init; }
    public long DataVencimento { get; init; }
    public long DataCadastro { get; init; }
    public int IdStatus { get; init; }
    public string StatusDescricao { get; init; } = "";
    public bool Pago { get; init; }
    public string PrazoPagto { get; init; } = "";
    public int IdFormaPagto { get; init; }
    public int IdFormulaPagto { get; init; }
    public int IdVendedor { get; init; }
    public IReadOnlyList<ParcelaConta> Parcelas { get; init; } = [];
}

/// <summary>Critérios da lista de contas (filtra por tipo).</summary>
public sealed record ContaFiltro(
    TipoConta Tipo,
    string? Termo = null,
    string OrdenarPor = "vencimento",
    bool Descendente = true,
    int Pagina = 1,
    int Tamanho = 50,
    IReadOnlyDictionary<string, string>? Filtros = null);

/// <summary>Dados para gerar o título a partir do pedido (uma parcela por vencimento).</summary>
public sealed record GeracaoConta
{
    public int IdPedido { get; init; }
    public int IdEmpresa { get; init; }
    public int IdVendedor { get; init; }
    public decimal Valor { get; init; }
    public string PrazoPagto { get; init; } = "";
    public int IdFormaPagto { get; init; }
    public int IdFormulaPagto { get; init; }
    public string Historico { get; init; } = "";
    public IReadOnlyList<ParcelaGeracao> Parcelas { get; init; } = [];
}

/// <summary>Uma parcela a gerar (vencimento do pedido → item de conta).</summary>
public sealed record ParcelaGeracao(int Parcela, long DataVencto, decimal Valor);

/// <summary>Dados p/ criar um título AVULSO (digitado, sem pedido de origem). Fiel ao legado: o
/// correntista (cliente/fornecedor) é gravado em arq_*.idDebito; idPedido fica 0. Parcelas manuais.</summary>
public sealed record ContaAvulsa
{
    public int IdCorrentista { get; init; }
    public int IdEmpresa { get; init; }
    public int IdVendedor { get; init; }
    public int IdTipoDocto { get; init; }
    public int IdFormulaPagto { get; init; }
    public int IdFormaPagto { get; init; }
    public int IdTransContabil { get; init; }
    public string Documento { get; init; } = "";
    public long DataCompetencia { get; init; }
    public decimal Valor { get; init; }
    public string PrazoPagto { get; init; } = "";
    public string Historico { get; init; } = "";
    public IReadOnlyList<ParcelaGeracao> Parcelas { get; init; } = [];
}

/// <summary>Entrada de uma baixa (pagamento de parcela) — fiel ao legado: além do pago, carrega
/// desconto, juros, devolução (+NF) e a contabilização (transação + conta débito/crédito).</summary>
public sealed record BaixaInput(
    int IdFormaPagto, int IdBanco, long DataPagto, decimal ValorPago, string Observacao,
    decimal Desconto = 0, decimal Juros = 0, decimal Devolucao = 0, string NfDevolucao = "",
    int IdTransContabil = 0, int IdContaDeb = 0, int IdContaCred = 0,
    string NumeroCheque = "", long DataChequeBomPara = 0);

/// <summary>Dados da parcela necessários para validar a baixa (pendência atual + emissão do título).</summary>
public sealed record InfoParcela(decimal ValorPendente, long Emissao, string CorrentistaNome, string Documento);

public interface IContaRepository
{
    Task<PagedResult<ContaListItem>> ListarAsync(ContaFiltro filtro, CancellationToken ct = default);
    Task<Conta?> ObterAsync(TipoConta tipo, int id, CancellationToken ct = default);
    /// <summary>True se já existe título do pedido nesse tipo (idempotência da geração).</summary>
    Task<bool> ExisteDoPedidoAsync(TipoConta tipo, int idPedido, CancellationToken ct = default);
    /// <summary>Gera o título + parcelas a partir do pedido. Retorna o id do título.</summary>
    Task<int> GerarDoPedidoAsync(TipoConta tipo, GeracaoConta conta, CancellationToken ct = default);
    /// <summary>Cria um título AVULSO (sem pedido): cabeçalho + parcelas manuais. Retorna o id.</summary>
    Task<int> CriarAvulsoAsync(TipoConta tipo, ContaAvulsa dados, CancellationToken ct = default);
    /// <summary>Info da parcela p/ validar a baixa (pendência + emissão + correntista). Null se não existe.</summary>
    Task<InfoParcela?> ObterInfoParcelaAsync(TipoConta tipo, int idParcela, CancellationToken ct = default);

    /// <summary>Baixa (paga) uma parcela: registra o pagamento (+desconto/juros/devolução), atualiza parcela
    /// e status do título, e gera o(s) lançamento(s) contábil(eis) em arq_lancto.</summary>
    Task<bool> BaixarAsync(TipoConta tipo, int idParcela, BaixaInput baixa, CancellationToken ct = default);

    /// <summary>Estorna uma baixa: apaga a baixa (arq_*itensparc) + seus lançamentos (arq_lancto) e
    /// recalcula a pendência/status da parcela e do título. False se a baixa não existe.</summary>
    Task<bool> EstornarBaixaAsync(TipoConta tipo, int idBaixa, CancellationToken ct = default);

    /// <summary>True se o título tem ao menos uma baixa (arq_*itensparc) em qualquer parcela.
    /// Usado pela trava do cancelamento (subDelete só cancela título SEM baixas) — o status do
    /// cabeçalho NÃO serve p/ isso: uma baixa parcial deixa o item Pago='N' e o título volta a Pendente.</summary>
    Task<bool> TituloTemBaixasAsync(TipoConta tipo, int id, CancellationToken ct = default);

    /// <summary>Cancela o título (status do cabeçalho + itens → Cancelada). Fiel ao legado subDelete;
    /// a regra "sem baixas" é validada no service. Não toca baixas/lançamentos.</summary>
    Task<bool> CancelarTituloAsync(TipoConta tipo, int id, CancellationToken ct = default);

    /// <summary>Cancela o(s) título(s) do pedido (receber→34, pagar→30) — usado no cancelamento da nota.</summary>
    Task CancelarDoPedidoAsync(int idPedido, CancellationToken ct = default);

    /// <summary>EXCLUI os títulos do pedido (conta + itens + parcelas, receber e pagar) — ao reabrir
    /// um pedido Confirmado, p/ o re-confirmar gerar do zero.</summary>
    Task ExcluirDoPedidoAsync(int idPedido, CancellationToken ct = default);

    /// <summary>Grava o Documento (nº da nota) no(s) título(s) do pedido.</summary>
    Task DefinirDocumentoDoPedidoAsync(int idPedido, string documento, CancellationToken ct = default);
}
