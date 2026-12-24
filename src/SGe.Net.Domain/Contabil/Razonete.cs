namespace SGe.Net.Domain.Contabil;

/// <summary>Uma linha do razonete (um lançamento de arq_lancto na conta), com saldo corrente acumulado.</summary>
public sealed record RazoneteLinha
{
    public long Data { get; init; }
    public string Historico { get; init; } = "";
    public string Documento { get; init; } = "";
    public decimal Debito { get; init; }
    public decimal Credito { get; init; }
    public decimal Saldo { get; init; }
}

/// <summary>Razonete (razão) de uma conta contábil num período. Fiel ao clsExtratoConta:
/// saldo = SaldoInicial + Σdébitos − Σcréditos (sinal independe da natureza).</summary>
public sealed record Razonete
{
    public int IdConta { get; init; }
    public string ContaCodigo { get; init; } = "";
    public string ContaDescricao { get; init; } = "";
    /// <summary>Saldo anterior ao início do período (= SaldoInicial da conta + movimento antes do início).</summary>
    public decimal SaldoAnterior { get; init; }
    public decimal TotalDebito { get; init; }
    public decimal TotalCredito { get; init; }
    public decimal SaldoFinal { get; init; }
    public IReadOnlyList<RazoneteLinha> Linhas { get; init; } = [];
}

public sealed record RazoneteFiltro(int IdConta, long DataInicio, long DataFim);

/// <summary>Linha da lista de lançamentos contábeis (arq_lancto) com nomes das contas resolvidos.</summary>
public sealed record LanctoContabil
{
    public int Id { get; init; }
    public long Data { get; init; }
    public int IdContaDeb { get; init; }
    public string ContaDeb { get; init; } = "";
    public int IdContaCred { get; init; }
    public string ContaCred { get; init; } = "";
    public string Historico { get; init; } = "";
    public string Documento { get; init; } = "";
    public decimal Valor { get; init; }
}

/// <summary>Entrada de um lançamento contábil manual (partida dobrada simples: 1 débito × 1 crédito).</summary>
public sealed record LanctoInput(
    int IdContaDeb, int IdContaCred, decimal Valor, long DataLancto, string Historico, string Documento, int IdTransContabil);

public sealed record LanctoFiltro(long DataInicio, long DataFim, int IdConta = 0);

/// <summary>Linha do balancete: uma conta com débitos/créditos do período + saldos.</summary>
public sealed record BalanceteLinha
{
    public int IdConta { get; init; }
    public string Codigo { get; init; } = "";
    public string Descricao { get; init; } = "";
    public int IdNatureza { get; init; }   // 1=Sintética, 2=Analítica
    public decimal SaldoAnterior { get; init; }
    public decimal Debito { get; init; }
    public decimal Credito { get; init; }
    public decimal Saldo { get; init; }
}

/// <summary>Nó do plano de contas hierárquico (árvore por prefixo do Código) com saldo consolidado.</summary>
public sealed record PlanoContaNo
{
    public int IdConta { get; init; }
    public string Codigo { get; init; } = "";
    public string Descricao { get; init; } = "";
    public int IdNatureza { get; init; }
    public int Nivel { get; init; }
    public decimal Saldo { get; init; }   // consolidado (inclui descendentes)
}

public interface IContabilRepository
{
    /// <summary>Monta o razonete da conta no período. Null se a conta não existe.</summary>
    Task<Razonete?> RazoneteAsync(RazoneteFiltro filtro, CancellationToken ct = default);

    /// <summary>Lista lançamentos contábeis do período (opcionalmente de uma conta).</summary>
    Task<IReadOnlyList<LanctoContabil>> ListarLanctosAsync(LanctoFiltro filtro, CancellationToken ct = default);
    /// <summary>Cria um lançamento manual (1 débito × 1 crédito). Retorna o id.</summary>
    Task<int> CriarLanctoAsync(LanctoInput input, CancellationToken ct = default);
    /// <summary>Exclui (estorna) um lançamento. False se não existe.</summary>
    Task<bool> ExcluirLanctoAsync(int idLancto, CancellationToken ct = default);

    /// <summary>Balancete: todas as contas com Σdébitos/Σcréditos e saldo no período.</summary>
    Task<IReadOnlyList<BalanceteLinha>> BalanceteAsync(long dataInicio, long dataFim, CancellationToken ct = default);

    /// <summary>Plano de contas hierárquico (árvore por prefixo do Código) com saldo consolidado até a data.</summary>
    Task<IReadOnlyList<PlanoContaNo>> PlanoHierarquicoAsync(long dataAte, CancellationToken ct = default);

    /// <summary>Retorna o mapa idConta → idNatureza (1=Sintética, 2=Analítica) para validação de lançamentos.</summary>
    Task<IReadOnlyDictionary<int, int>> ObterNaturezasContasAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);
}
