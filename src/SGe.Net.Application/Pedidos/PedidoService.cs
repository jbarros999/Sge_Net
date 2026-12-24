using SGe.Net.Application.Common;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Estoque;
using SGe.Net.Domain.Financeiro;
using SGe.Net.Domain.Fiscal;
using SGe.Net.Domain.NotasFiscais;
using SGe.Net.Domain.Pedidos;
using SGe.Net.Domain.Produtos;

namespace SGe.Net.Application.Pedidos;

/// <summary>
/// Use cases do Pedido. O cálculo fiscal reusa o motor (NotaFiscal/ItemNotaFiscal): o service monta
/// o agregado a partir dos itens, prefillando os parâmetros fiscais do produto, e grava os resultados.
/// Fonte única de cálculo (servidor) — o front só faz preview via Calcular.
/// </summary>
public sealed class PedidoService(
    IPedidoRepository repositorio, IProdutoRepository produtos, IRegrasFiscaisRepository regras,
    IContaRepository contas, IEstoqueRepository estoque, INotaFiscalRepository notas)
{
    public async Task<PagedResult<PedidoListItemDto>> ListarAsync(PedidoFiltro filtro, CancellationToken ct = default)
    {
        PagedResult<PedidoListItem> page = await repositorio.ListarAsync(filtro, ct);
        var itens = page.Itens
            .Select(p => new PedidoListItemDto(p.Id, p.DataPedido, p.IdCorrentista, p.CorrentistaNome, p.TotalPedido, p.StatusDescricao, p.Cancelado))
            .ToList();
        return new PagedResult<PedidoListItemDto>(itens, page.Total, page.Pagina, page.Tamanho);
    }

    public async Task<PedidoDto?> ObterAsync(int id, CancellationToken ct = default)
    {
        Pedido? p = await repositorio.ObterAsync(id, ct);
        return p is null ? null : Mapear(p);
    }

    /// <summary>Calcula o pedido (fiscal + totais) sem persistir — preview ao vivo do front.</summary>
    public async Task<PedidoDto> CalcularAsync(PedidoInputDto dto, CancellationToken ct = default)
    {
        Pedido calculado = await MontarCalculadoAsync(dto, ct);
        return Mapear(calculado);
    }

    public async Task<PedidoDto> CriarAsync(PedidoInputDto dto, CancellationToken ct = default)
    {
        Validar(dto);
        Pedido calculado = await MontarCalculadoAsync(dto, ct);
        int id = await repositorio.CriarAsync(calculado, ct);
        return (await ObterAsync(id, ct))!;
    }

    public async Task<PedidoDto?> AtualizarAsync(int id, PedidoInputDto dto, CancellationToken ct = default)
    {
        // Fiel ao legado: só pedidos em Aberto podem ser alterados (confirmado/faturado/cancelado travam).
        Pedido? existente = await repositorio.ObterAsync(id, ct);
        if (existente is null) return null;
        if (existente.IdStatus != Pedido.StatusAberto(existente.Tipo))
            throw new ValidacaoException(new[] { "Apenas pedidos em Aberto podem ser alterados." });

        Validar(dto);
        Pedido calculado = await MontarCalculadoAsync(dto, ct);
        bool ok = await repositorio.AtualizarAsync(id, calculado, ct);
        return ok ? await ObterAsync(id, ct) : null;
    }

    public async Task<bool> CancelarAsync(int id, CancellationToken ct = default)
    {
        // Fiel ao legado: pedido Faturado não pode ser cancelado.
        Pedido? existente = await repositorio.ObterAsync(id, ct);
        if (existente is null) return false;
        if (Pedido.EhFaturado(existente.IdStatus))
            throw new ValidacaoException(new[] { "Pedidos Faturados não podem ser cancelados." });

        // Decisão do dono (2026-06-16): se já estava Confirmado, cancelar ESTORNA os efeitos
        // (apaga nota/contas + reverte estoque, igual ao Reabrir) antes de marcar Cancelado —
        // evita deixar financeiro/estoque/nota órfãos.
        if (existente.IdStatus == Pedido.StatusConfirmado(existente.Tipo))
            await EstornarEfeitosAsync(id, ct);

        return await repositorio.CancelarAsync(id, ct);
    }

    /// <summary>Estorno completo dos efeitos do Confirmar: exclui nota, títulos financeiros e movimento
    /// de estoque do pedido. Usado pelo Reabrir e pelo Cancelar de um pedido Confirmado.</summary>
    private async Task EstornarEfeitosAsync(int id, CancellationToken ct)
    {
        await notas.ExcluirDoPedidoAsync(id, ct);
        await contas.ExcluirDoPedidoAsync(id, ct);
        await estoque.ExcluirDoPedidoAsync(id, ct);
    }

    /// <summary>
    /// Confirma o pedido (status → Confirmado) e gera a conta a receber (saída) ou a pagar (entrada),
    /// dirigido pela flag CReceber/CPagar da natureza (pilar data-driven). Idempotente: não gera 2x.
    /// </summary>
    public async Task<PedidoDto?> ConfirmarAsync(int id, CancellationToken ct = default)
    {
        Pedido? p = await repositorio.ObterAsync(id, ct);
        if (p is null) return null;

        // Só pedidos em Aberto podem ser confirmados (fiel ao legado; também blinda o confirmar em lote).
        if (p.IdStatus != Pedido.StatusAberto(p.Tipo))
            throw new ValidacaoException(new[] { "Apenas pedidos em Aberto podem ser confirmados." });

        var (cReceber, cPagar, temEstoque) = await repositorio.FlagsNaturezaAsync(p.IdNatureza1, ct);
        bool entrada = p.Tipo == TipoPedido.Entrada;

        // Regra do dono (2026-06-16): venda não pode deixar estoque negativo — bloqueia o Confirmar
        // se algum produto não tiver saldo suficiente. Validado ANTES de mudar status / gerar efeitos.
        if (!entrada && temEstoque)
            await ValidarEstoqueDisponivelAsync(p, ct);

        await repositorio.DefinirStatusAsync(id, Pedido.StatusConfirmado(p.Tipo), ct);

        TipoConta tipoConta = entrada ? TipoConta.Pagar : TipoConta.Receber;
        bool geraFinanceiro = entrada ? cPagar : cReceber;

        // (a) Financeiro — conta a receber (saída) / a pagar (entrada).
        if (geraFinanceiro && !await contas.ExisteDoPedidoAsync(tipoConta, id, ct))
        {
            // Vencimentos: usa os do front se vierem (edição manual); senão CALCULA no servidor a partir
            // do PrazoPagto (funCalcVenctos do legado) — não cai mais num único parcelão.
            string formula = await repositorio.CodigoFormulaPagtoAsync(p.IdFormulaPagto, ct);
            var parcelas = p.Vencimentos.Count > 0
                ? p.Vencimentos.Select(v => new ParcelaGeracao(v.Parcela, v.DataVencto, v.Valor)).ToList()
                : CalcularVencimentos(p.DataPedido, p.PrazoPagto, p.TotalPedido, formula);
            await contas.GerarDoPedidoAsync(tipoConta, new GeracaoConta
            {
                IdPedido = id,
                IdEmpresa = 0,
                IdVendedor = p.IdVendedor,
                Valor = p.TotalPedido,
                PrazoPagto = p.PrazoPagto,
                IdFormaPagto = p.IdFormaPagto,
                IdFormulaPagto = p.IdFormulaPagto,
                Historico = $"Pedido {id}",
                Parcelas = parcelas,
            }, ct);
        }

        // (b) Estoque — baixa (saída) / entrada (compra), gated pela natureza.
        if (temEstoque && !await estoque.ExisteMovimentoAsync(id, ct))
        {
            var movimentos = p.Itens
                .Select(i => new MovimentoItem(i.IdProduto, i.Quantidade, i.IdUnidade, i.Unidade, i.PrecoUnitario)).ToList();
            await estoque.MovimentarPedidoAsync(id, p.IdNatureza1, entrada, movimentos, ct);
        }

        // (c) Nota Fiscal (sempre, como o legado) — e amarra o nº no Documento do financeiro.
        if (!await notas.ExisteDoPedidoAsync(id, ct))
        {
            int numero = await notas.GerarDoPedidoAsync(id, ct);
            await contas.DefinirDocumentoDoPedidoAsync(id, numero.ToString(), ct);
        }

        return await ObterAsync(id, ct);
    }

    /// <summary>
    /// Confirma vários pedidos de uma vez (marcados na lista). Cada um é confirmado de forma independente
    /// (gera nota/estoque/financeiro); falhas (ex.: estoque insuficiente, não-Aberto) não abortam os demais
    /// — retorna um resultado por pedido.
    /// </summary>
    public async Task<IReadOnlyList<ResultadoLoteDto>> ConfirmarLoteAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        var resultados = new List<ResultadoLoteDto>();
        foreach (int id in ids.Distinct())
        {
            try
            {
                PedidoDto? p = await ConfirmarAsync(id, ct);
                resultados.Add(p is null
                    ? new ResultadoLoteDto(id, false, new[] { "Pedido não encontrado." })
                    : new ResultadoLoteDto(id, true, []));
            }
            catch (ValidacaoException ex)
            {
                resultados.Add(new ResultadoLoteDto(id, false, ex.Erros.ToList()));
            }
        }
        return resultados;
    }

    /// <summary>
    /// Reabre um pedido Confirmado (→ Aberto). Estorno COMPLETO: exclui os títulos financeiros, reverte
    /// e apaga o movimento de estoque, e exclui a nota gerada — de modo que o re-confirmar gere tudo do
    /// zero. Só Confirmado pode reabrir (Aberto não precisa; Faturado/Cancelado não revertem por aqui).
    /// </summary>
    public async Task<PedidoDto?> ReabrirAsync(int id, CancellationToken ct = default)
    {
        Pedido? p = await repositorio.ObterAsync(id, ct);
        if (p is null) return null;
        if (p.IdStatus != Pedido.StatusConfirmado(p.Tipo))
            throw new ValidacaoException(new[] { "Apenas pedidos Confirmados podem voltar para Aberto." });

        await EstornarEfeitosAsync(id, ct);
        await repositorio.DefinirStatusAsync(id, Pedido.StatusAberto(p.Tipo), ct);

        return await ObterAsync(id, ct);
    }

    /// <summary>Bloqueia a venda se algum produto não tem saldo p/ a quantidade pedida (estoque não pode
    /// ficar negativo). Agrega por produto (o mesmo produto pode aparecer em várias linhas).</summary>
    private async Task ValidarEstoqueDisponivelAsync(Pedido p, CancellationToken ct)
    {
        var porProduto = p.Itens
            .GroupBy(i => i.IdProduto)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.Quantidade));

        IReadOnlyDictionary<int, decimal> saldos = await estoque.ObterSaldosAsync(porProduto.Keys.ToList(), ct);

        var faltas = new List<string>();
        foreach (var (idProduto, qtd) in porProduto)
        {
            decimal saldo = saldos.TryGetValue(idProduto, out var s) ? s : 0;
            if (qtd > saldo)
            {
                ItemPedido item = p.Itens.First(i => i.IdProduto == idProduto);
                string nome = !string.IsNullOrWhiteSpace(item.Descricao) ? item.Descricao : $"produto {idProduto}";
                faltas.Add($"{nome} — pedido {qtd:0.###}, disponível {saldo:0.###}.");
            }
        }

        if (faltas.Count > 0)
            throw new ValidacaoException(
                new[] { "Estoque insuficiente para confirmar a venda:" }.Concat(faltas).ToList());
    }

    // ---------------------------------------------------------------- cálculo (motor fiscal)

    /// <summary>Calcula as parcelas a partir do PrazoPagto (dias separados por vírgula, ex.: "30,60,90") e da
    /// fórmula de pagamento (DD/FS/FD/FQ/FM), fiel ao funCalcVenctos (modRST.bas): a data-base é primeiro
    /// AJUSTADA pela fórmula e cada vencimento = base ajustada + N dias; valor dividido igualmente com o resto
    /// na última. PrazoPagto vazio/inválido → 1 parcela na data ajustada.</summary>
    private static List<ParcelaGeracao> CalcularVencimentos(long dataBase, string? prazo, decimal total, string? formula)
    {
        var dias = (prazo ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, out var d) ? d : -1).Where(d => d >= 0).ToList();
        if (dias.Count == 0) dias = [0];
        int n = dias.Count;
        decimal baseParc = Math.Round(total / n, 2);

        DateTime baseAjustada = AjustarDataBaseFormula(
            DateTimeOffset.FromUnixTimeSeconds(dataBase).LocalDateTime.Date, formula);

        var lista = new List<ParcelaGeracao>(n);
        decimal acumulado = 0;
        for (int i = 0; i < n; i++)
        {
            decimal valor = i == n - 1 ? total - acumulado : baseParc;
            acumulado += valor;
            long epoch = new DateTimeOffset(DateTime.SpecifyKind(baseAjustada.AddDays(dias[i]), DateTimeKind.Local))
                .ToUnixTimeSeconds();
            lista.Add(new ParcelaGeracao(i + 1, epoch, valor));
        }
        return lista;
    }

    /// <summary>Ajusta a data-base pela fórmula de pagamento (fiel ao funCalcVenctos/modRST.bas):
    /// DD = sem ajuste · FS = próximo domingo · FD = decêndio (dia 10/20 ou 1º do mês seguinte) ·
    /// FQ = quinzena (dia 15 ou 1º do seguinte) · FM = último dia do mês.</summary>
    private static DateTime AjustarDataBaseFormula(DateTime d, string? formula) =>
        (formula ?? "").Trim().ToUpperInvariant() switch
        {
            "FS" => d.AddDays(7 - (int)d.DayOfWeek),
            "FD" => d.Day <= 10 ? new DateTime(d.Year, d.Month, 10)
                  : d.Day <= 20 ? new DateTime(d.Year, d.Month, 20)
                  : new DateTime(d.Year, d.Month, 1).AddMonths(1),
            "FQ" => d.Day <= 15 ? new DateTime(d.Year, d.Month, 15)
                  : new DateTime(d.Year, d.Month, 1).AddMonths(1),
            "FM" => new DateTime(d.Year, d.Month, DateTime.DaysInMonth(d.Year, d.Month)),
            _ => d, // DD, vazio ou desconhecido = dias corridos a partir da própria data
        };

    private async Task<Pedido> MontarCalculadoAsync(PedidoInputDto dto, CancellationToken ct)
    {
        TipoPedido tipo = ParseTipo(dto.Tipo);
        var entradas = dto.Itens ?? [];

        // INSS produtor rural (2,3%) só incide na ENTRADA quando a categoria do correntista é "com desc. INSS";
        // só busca a categoria nesse caso (a regra mora em NotaFiscal.CalcularTotais).
        string categoria = tipo == TipoPedido.Entrada
            ? await repositorio.ObterCategoriaCorrentistaAsync(dto.IdCorrentista, ct)
            : "";

        var nota = new NotaFiscal
        {
            Frete = dto.Frete,
            Seguro = dto.Seguro,
            Despesas = dto.Despesas,
            Desconto = dto.Desconto,
            Entrada = tipo == TipoPedido.Entrada,
            CategoriaCorrentista = categoria,
        };

        // CFOP das naturezas do cabeçalho: item tributado usa a 1ª (CFOP1); isento usa a 2ª (CFOP2) se houver.
        string cfop1 = await repositorio.CfopNaturezaAsync(dto.IdNatureza1, ct);
        string cfop2 = dto.IdNatureza2 > 0 ? await repositorio.CfopNaturezaAsync(dto.IdNatureza2, ct) : "";

        var itensCalculados = new List<ItemPedido>(entradas.Count);
        foreach (ItemPedidoInputDto ent in entradas)
        {
            ProdutoFiscal? pf = await produtos.ObterFiscalAsync(ent.IdProduto, ct);
            decimal total = (ent.Quantidade * ent.PrecoUnitario) - ent.Desconto;
            if (total < 0) total = 0;

            var itemNf = new ItemNotaFiscal
            {
                TotalProduto = total,
                IcmsAliquota = pf?.IcmsAliquota ?? 0,
                IcmsIncidencia = pf?.IcmsIncidencia ?? 0,
                IcmsIva = pf?.Iva ?? 0,
                IpiAliquota = pf?.IpiAliquota ?? 0,
                IpiIncidencia = pf?.IpiIncidencia ?? 0,
                PisAliquota = pf?.PisAliquota ?? 0,
                PisIncidencia = pf?.PisIncidencia ?? 0,
                CofinsAliquota = pf?.CofinsAliquota ?? 0,
                CofinsIncidencia = pf?.CofinsIncidencia ?? 0,
            };
            RegraFiscal regra = (pf is not null ? regras.ObterPorIdSitTrib(pf.IdSitTrib) : null)
                ?? new RegraFiscal("", false, false, false, false);
            itemNf.CalcularImpostos(regra);
            nota.AdicionarItem(itemNf);

            // Natureza/CFOP do item: isento → 2ª natureza (CFOP2) se houver; senão a 1ª (CFOP1).
            bool usaSegunda = itemNf.Isento && dto.IdNatureza2 > 0;
            int natItem = usaSegunda ? dto.IdNatureza2 : dto.IdNatureza1;
            string cfopItem = usaSegunda ? cfop2 : cfop1;

            itensCalculados.Add(new ItemPedido
            {
                IdProduto = ent.IdProduto,
                IdUnidade = pf?.IdUnidade ?? 0,
                IdSitTrib = pf?.IdSitTrib ?? 0,
                IdNatureza = natItem,
                Cfop = cfopItem,
                Codigo = pf?.Codigo ?? "",
                Descricao = pf?.Descricao ?? "",
                Unidade = pf?.Unidade ?? "",
                Quantidade = ent.Quantidade,
                PrecoUnitario = ent.PrecoUnitario,
                Desconto = ent.Desconto,
                TotalProduto = total,
                IcmsAliquota = itemNf.IcmsAliquota,
                IcmsIncidencia = itemNf.IcmsIncidencia,
                Iva = itemNf.IcmsIva,
                IpiAliquota = itemNf.IpiAliquota,
                IpiIncidencia = itemNf.IpiIncidencia,
                IdSitPis = pf?.IdSitPis ?? 0,
                PisIncidencia = itemNf.PisIncidencia,
                PisAliquota = itemNf.PisAliquota,
                IdSitCofins = pf?.IdSitCofins ?? 0,
                CofinsIncidencia = itemNf.CofinsIncidencia,
                CofinsAliquota = itemNf.CofinsAliquota,
                IdSitIpi = pf?.IdSitIpi ?? 0,
                IcmsBase = itemNf.IcmsBaseCalculo,
                IcmsValor = itemNf.IcmsValor,
                IcmsBaseSt = itemNf.IcmsBaseSubstituicao,
                IcmsValorSt = itemNf.IcmsValorSubstituicao,
                IpiBase = itemNf.IpiBaseCalculo,
                IpiValor = itemNf.IpiValor,
                PisBase = itemNf.PisBase,
                PisValor = itemNf.PisValor,
                CofinsBase = itemNf.CofinsBase,
                CofinsValor = itemNf.CofinsValor,
            });
        }

        TotaisNotaFiscal t = nota.CalcularTotais();

        return new Pedido
        {
            Tipo = tipo,
            IdCorrentista = dto.IdCorrentista,
            IdVendedor = dto.IdVendedor,
            IdTransportador = dto.IdTransportador,
            IdNatureza1 = dto.IdNatureza1,
            IdNatureza2 = dto.IdNatureza2,
            IdFormaPagto = dto.IdFormaPagto,
            IdFormulaPagto = dto.IdFormulaPagto,
            PrazoPagto = dto.PrazoPagto ?? "",
            Frete = dto.Frete,
            Seguro = dto.Seguro,
            Despesas = dto.Despesas,
            Desconto = dto.Desconto,
            Observacao = dto.Observacao ?? "",
            TotalProduto = t.TotalProdutos,
            TotalPedido = t.TotalNota,
            IcmsBase = t.BaseIcms,
            IcmsValor = t.ValorIcms,
            IcmsIsento = t.IcmsIsento,
            IcmsOutros = t.IcmsOutros,
            IcmsBaseSt = t.BaseIcmsSt,
            IcmsValorSt = t.ValorIcmsSt,
            IpiBase = t.BaseIpi,
            IpiValor = t.ValorIpi,
            InssValor = t.InssValor,
            PisBase = t.BasePis,
            PisValor = t.ValorPis,
            CofinsBase = t.BaseCofins,
            CofinsValor = t.ValorCofins,
            Itens = itensCalculados,
            Vencimentos = (dto.Vencimentos ?? []).Select(v => new Vencimento
            {
                Parcela = v.Parcela,
                DataVencto = v.DataVencto,
                Valor = v.Valor,
            }).ToList(),
        };
    }

    // Validações fiéis ao legado (clsPedido:12272-12293 cabeçalho; 10961-10976 itens).
    private static void Validar(PedidoInputDto d)
    {
        var erros = new List<string>();
        if (d.IdCorrentista <= 0) erros.Add("O correntista é obrigatório.");
        if (d.IdVendedor <= 0) erros.Add("O vendedor/comprador é obrigatório.");
        if (d.IdNatureza1 <= 0) erros.Add("A natureza de operação (CFOP) é obrigatória.");
        if (d.IdFormaPagto <= 0) erros.Add("A forma de pagamento é obrigatória.");
        if (d.IdFormulaPagto <= 0) erros.Add("A fórmula de pagamento é obrigatória.");
        if (string.IsNullOrWhiteSpace(d.PrazoPagto)) erros.Add("O prazo de pagamento é obrigatório.");

        if (d.Itens is null || d.Itens.Count == 0)
        {
            erros.Add("Inclua ao menos um item.");
        }
        else
        {
            for (int i = 0; i < d.Itens.Count; i++)
            {
                ItemPedidoInputDto it = d.Itens[i];
                if (it.Quantidade * it.PrecoUnitario - it.Desconto <= 0)
                    erros.Add($"O total do item {i + 1} não pode ser zero.");
            }
        }

        if (erros.Count > 0) throw new ValidacaoException(erros);
    }

    private static TipoPedido ParseTipo(string? tipo) =>
        string.Equals(tipo, "entrada", StringComparison.OrdinalIgnoreCase) ? TipoPedido.Entrada : TipoPedido.Saida;

    private static PedidoDto Mapear(Pedido p) => new(
        p.Id, p.Tipo == TipoPedido.Entrada ? "entrada" : "saida", p.IdStatus, p.StatusDescricao, p.IdCorrentista,
        p.CorrentistaNome, p.IdVendedor, p.IdTransportador, p.IdNatureza1, p.IdNatureza2, p.IdFormaPagto, p.IdFormulaPagto, p.PrazoPagto,
        p.Frete, p.Seguro, p.Despesas, p.Desconto, p.Observacao, p.DataPedido,
        p.TotalProduto, p.TotalPedido, p.IcmsBase, p.IcmsValor, p.IcmsIsento, p.IcmsOutros, p.IcmsBaseSt, p.IcmsValorSt,
        p.IpiBase, p.IpiValor, p.InssValor, p.PisBase, p.PisValor, p.CofinsBase, p.CofinsValor,
        p.Itens.Select(i => new ItemPedidoDto(
            i.IdProduto, i.Codigo, i.Descricao, i.Unidade, i.IdUnidade, i.IdSitTrib,
            i.Quantidade, i.PrecoUnitario, i.Desconto, i.TotalProduto,
            i.IcmsBase, i.IcmsValor, i.IcmsBaseSt, i.IcmsValorSt, i.IpiValor, i.PisValor, i.CofinsValor, i.Cfop)).ToList(),
        p.Vencimentos.Select(v => new VencimentoDto(v.Parcela, v.DataVencto, v.Valor)).ToList());
}
