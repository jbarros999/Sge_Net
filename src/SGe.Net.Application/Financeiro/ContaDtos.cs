namespace SGe.Net.Application.Financeiro;

public sealed record ContaListItemDto(
    int Id, string Documento, int IdPedido, int IdCorrentista, string CorrentistaNome,
    decimal Valor, long DataVencimento, string StatusDescricao, bool Pago);

public sealed record BaixaDto(
    int Id, int IdFormaPagto, int IdBanco, long DataPagto, decimal ValorPago,
    decimal Desconto, decimal Juros, decimal Devolucao, string NumeroCheque = "");

public sealed record ParcelaContaDto(
    int Id, int Parcela, long DataVencto, decimal ValorPagar, decimal ValorPendente, decimal ValorPago,
    bool Pago, int IdStatus, IReadOnlyList<BaixaDto> Baixas);

public sealed record ContaDto(
    int Id, string Tipo, int IdPedido, int IdCorrentista, string CorrentistaNome, string Documento,
    decimal Valor, long DataVencimento, long DataCadastro, int IdStatus, string StatusDescricao, bool Pago,
    string PrazoPagto, IReadOnlyList<ParcelaContaDto> Parcelas);

/// <summary>Uma parcela de um título avulso (vencimento + valor digitados).</summary>
public sealed record ParcelaAvulsaDto(int Parcela, long DataVencto, decimal Valor);

/// <summary>Entrada para criar um título AVULSO (sem pedido). Correntista vai em idDebito (fiel ao legado).</summary>
public sealed record ContaAvulsaInputDto(
    int IdCorrentista, int IdEmpresa, int IdVendedor, int IdTipoDocto, int IdFormulaPagto, int IdFormaPagto,
    int IdTransContabil, string? Documento, long DataCompetencia, decimal Valor, string? PrazoPagto,
    string? Historico, IReadOnlyList<ParcelaAvulsaDto>? Parcelas);

/// <summary>Entrada de uma baixa (pagamento de parcela) — pago + desconto/juros/devolução + contabilização.
/// Quando a forma de pagamento é Cheque (idFormaPagto 2), NumeroCheque/DataChequeBomPara registram o cheque
/// emitido (CPagar) ou recebido (CReceber) em arq_cheques.</summary>
public sealed record BaixaInputDto(
    int IdFormaPagto, int IdBanco, long DataPagto, decimal ValorPago, string? Observacao,
    decimal Desconto = 0, decimal Juros = 0, decimal Devolucao = 0, string? NfDevolucao = null,
    int IdTransContabil = 0, int IdContaDeb = 0, int IdContaCred = 0,
    string? NumeroCheque = null, long DataChequeBomPara = 0);
