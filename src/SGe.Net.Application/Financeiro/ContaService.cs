using SGe.Net.Application.Common;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Financeiro;

namespace SGe.Net.Application.Financeiro;

/// <summary>Use cases de Contas a Receber/Pagar (consulta + baixa). Genérico por tipo.</summary>
public sealed class ContaService(IContaRepository repositorio)
{
    public async Task<PagedResult<ContaListItemDto>> ListarAsync(ContaFiltro filtro, CancellationToken ct = default)
    {
        PagedResult<ContaListItem> page = await repositorio.ListarAsync(filtro, ct);
        var itens = page.Itens
            .Select(c => new ContaListItemDto(c.Id, c.Documento, c.IdPedido, c.IdCorrentista, c.CorrentistaNome,
                c.Valor, c.DataVencimento, c.StatusDescricao, c.Pago))
            .ToList();
        return new PagedResult<ContaListItemDto>(itens, page.Total, page.Pagina, page.Tamanho);
    }

    public async Task<ContaDto?> ObterAsync(TipoConta tipo, int id, CancellationToken ct = default)
    {
        Conta? c = await repositorio.ObterAsync(tipo, id, ct);
        return c is null ? null : Mapear(tipo, c);
    }

    /// <summary>Valida (fiel ao legado) e baixa a parcela. Regras: data não-branca/futura/anterior à emissão;
    /// recebido (pago+desconto+devolução) ≤ saldo da parcela; devolução exige NF; contabilização obrigatória
    /// quando há valor; linha não-vazia.</summary>
    public async Task<bool> BaixarAsync(TipoConta tipo, int idParcela, BaixaInputDto dto, CancellationToken ct = default)
    {
        InfoParcela? info = await repositorio.ObterInfoParcelaAsync(tipo, idParcela, ct);
        if (info is null) return false;

        decimal recebido = dto.ValorPago + dto.Desconto + dto.Devolucao;
        long hoje = DateTimeOffset.Now.ToUnixTimeSeconds();
        var erros = new List<string>();

        if (dto.DataPagto <= 0) erros.Add("Informe a data do recebimento/pagamento.");
        else
        {
            if (dto.DataPagto > hoje + 86400) erros.Add("A data não pode ser futura.");
            // Tolerância de 1 dia: a emissão é timestamp completo e a baixa é data-dia (00:00) — sem a
            // folga, uma baixa no MESMO dia da emissão cairia como "anterior". Pega só datas realmente antes.
            if (info.Emissao > 0 && dto.DataPagto < info.Emissao - 86400) erros.Add("A data não pode ser anterior à emissão do título.");
        }
        if (dto.ValorPago < 0 || dto.Desconto < 0 || dto.Juros < 0 || dto.Devolucao < 0)
            erros.Add("Os valores não podem ser negativos.");
        if (recebido <= 0 && dto.Juros <= 0)
            erros.Add("Informe ao menos um valor (pago, desconto, devolução ou juros).");
        if (recebido > info.ValorPendente + 0.001m)
            erros.Add($"O valor recebido ({recebido:0.00}) não pode ser maior que o saldo da parcela ({info.ValorPendente:0.00}).");
        if (dto.Devolucao > 0 && string.IsNullOrWhiteSpace(dto.NfDevolucao))
            erros.Add("Devolução exige o número da NF de devolução.");
        // Contabilização obrigatória quando há valor recebido (pago + desconto + devolução), fiel ao legado
        // clsCReceber.funSave:2730-2732 (dblPAGO = recebido+desconto+devolução). Antes exigia só em pago+juros,
        // o que deixava uma baixa só-desconto/só-devolução passar sem classificação contábil (gap auditoria #12).
        if (recebido > 0 && (dto.IdTransContabil <= 0 || dto.IdContaDeb <= 0 || dto.IdContaCred <= 0))
            erros.Add("Informe a transação contábil e as contas de débito e crédito.");
        if (dto.IdFormaPagto == FormaPagtoCheque && string.IsNullOrWhiteSpace(dto.NumeroCheque))
            erros.Add("Informe o número do cheque para baixa com forma de pagamento Cheque.");

        if (erros.Count > 0) throw new ValidacaoException(erros);

        return await repositorio.BaixarAsync(tipo, idParcela, new BaixaInput(
            dto.IdFormaPagto, dto.IdBanco, dto.DataPagto, dto.ValorPago, dto.Observacao ?? "",
            dto.Desconto, dto.Juros, dto.Devolucao, dto.NfDevolucao ?? "",
            dto.IdTransContabil, dto.IdContaDeb, dto.IdContaCred,
            dto.NumeroCheque ?? "", dto.DataChequeBomPara), ct);
    }

    private const int FormaPagtoCheque = 2; // tab_formapagto: CHQ (Cheque)

    public Task<bool> EstornarBaixaAsync(TipoConta tipo, int idBaixa, CancellationToken ct = default) =>
        repositorio.EstornarBaixaAsync(tipo, idBaixa, ct);

    /// <summary>Cria um título avulso (sem pedido). Valida correntista/valor/documento/parcelas e que a
    /// soma das parcelas feche com o valor do título (fiel ao legado, que digita as parcelas manualmente).</summary>
    public async Task<int> CriarAvulsoAsync(TipoConta tipo, ContaAvulsaInputDto dto, CancellationToken ct = default)
    {
        var parcelas = dto.Parcelas ?? [];
        var erros = new List<string>();
        if (dto.IdCorrentista <= 0) erros.Add("Selecione o cliente/fornecedor do título.");
        if (dto.Valor <= 0) erros.Add("O valor do título deve ser maior que zero.");
        if (string.IsNullOrWhiteSpace(dto.Documento)) erros.Add("Informe o documento do título.");
        if (parcelas.Count == 0) erros.Add("Informe ao menos uma parcela.");
        if (parcelas.Any(p => p.Valor <= 0)) erros.Add("Toda parcela deve ter valor maior que zero.");
        if (parcelas.Any(p => p.DataVencto <= 0)) erros.Add("Toda parcela deve ter data de vencimento.");
        if (parcelas.Count > 0 && Math.Abs(parcelas.Sum(p => p.Valor) - dto.Valor) > 0.01m)
            erros.Add($"A soma das parcelas ({parcelas.Sum(p => p.Valor):0.00}) deve igualar o valor do título ({dto.Valor:0.00}).");
        if (erros.Count > 0) throw new ValidacaoException(erros);

        return await repositorio.CriarAvulsoAsync(tipo, new ContaAvulsa
        {
            IdCorrentista = dto.IdCorrentista,
            IdEmpresa = dto.IdEmpresa,
            IdVendedor = dto.IdVendedor,
            IdTipoDocto = dto.IdTipoDocto,
            IdFormulaPagto = dto.IdFormulaPagto,
            IdFormaPagto = dto.IdFormaPagto,
            IdTransContabil = dto.IdTransContabil,
            Documento = dto.Documento!.Trim(),
            DataCompetencia = dto.DataCompetencia,
            Valor = dto.Valor,
            PrazoPagto = dto.PrazoPagto ?? "",
            Historico = dto.Historico ?? "",
            Parcelas = parcelas.Select(p => new ParcelaGeracao(p.Parcela, p.DataVencto, p.Valor)).ToList(),
        }, ct);
    }

    /// <summary>Cancela o título — só se NÃO tiver baixas, fiel ao legado subDelete. O status do cabeçalho
    /// não basta como trava: uma baixa parcial deixa o item Pago='N' e o título permanece Pendente.</summary>
    public async Task<bool> CancelarTituloAsync(TipoConta tipo, int id, CancellationToken ct = default)
    {
        Conta? c = await repositorio.ObterAsync(tipo, id, ct);
        if (c is null) return false;
        if (await repositorio.TituloTemBaixasAsync(tipo, id, ct))
            throw new ValidacaoException(new[] { "Apenas títulos sem baixas podem ser cancelados. Estorne as baixas primeiro." });
        return await repositorio.CancelarTituloAsync(tipo, id, ct);
    }

    public static TipoConta ParseTipo(string? tipo) =>
        string.Equals(tipo, "pagar", StringComparison.OrdinalIgnoreCase) ? TipoConta.Pagar : TipoConta.Receber;

    private static ContaDto Mapear(TipoConta tipo, Conta c) => new(
        c.Id, tipo == TipoConta.Pagar ? "pagar" : "receber", c.IdPedido, c.IdCorrentista, c.CorrentistaNome,
        c.Documento, c.Valor, c.DataVencimento, c.DataCadastro, c.IdStatus, c.StatusDescricao, c.Pago, c.PrazoPagto,
        c.Parcelas.Select(p => new ParcelaContaDto(p.Id, p.Parcela, p.DataVencto, p.ValorPagar, p.ValorPendente,
            p.ValorPago, p.Pago, p.IdStatus,
            p.Baixas.Select(b => new BaixaDto(b.Id, b.IdFormaPagto, b.IdBanco, b.DataPagto, b.ValorPago, b.Desconto, b.Juros, b.Devolucao, b.NumeroCheque)).ToList())).ToList());
}
