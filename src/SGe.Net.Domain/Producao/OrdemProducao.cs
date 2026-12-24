using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Producao;

/// <summary>Linha da lista de ordens de produção (arq_producao). Init-props (Dapper coage tipos).</summary>
public sealed record ProducaoListItem
{
    public int Id { get; init; }
    public string CodigoProduto { get; init; } = "";
    public string Produto { get; init; } = "";
    public decimal QuantPedida { get; init; }
    public decimal QuantBaixa { get; init; }
    public long Data { get; init; }
    public string StatusDescricao { get; init; } = "";
    public bool Produzido { get; init; }
}

/// <summary>
/// Lote candidato ao consumo numa produção: cruzamento composição(PA) × matéria-prima × lotes abertos.
/// Pesos: o lote é em UNIDADES (QtdeRecebida) com PesoRecebido kg/unidade; o consumo é em kg.
/// </summary>
public sealed record LoteCandidato
{
    public int IdLoteRecto { get; init; }
    public int LoteNumero { get; init; }
    public long DataColheita { get; init; }
    public int IdProduto { get; init; }
    public string CodigoProduto { get; init; } = "";
    public string Produto { get; init; } = "";
    public string Produtor { get; init; } = "";
    public int IdUnidade { get; init; }
    /// <summary>Peso por unidade do lote (kg) — PesoRecebido.</summary>
    public decimal PesoLote { get; init; }
    /// <summary>Saldo em unidades = QtdeRecebida − QtdeSaida − QtdeProducao.</summary>
    public decimal SaldoUnidades { get; init; }
    /// <summary>Saldo disponível em kg = SaldoUnidades × PesoLote.</summary>
    public decimal DisponivelKg { get; init; }
    /// <summary>Peso da composição: kg desta MP por unidade de produto acabado.</summary>
    public decimal PesoItem { get; init; }
}

/// <summary>Item consumido na produção (um lote de MP). QuantProduzida/QuantDisponivel em kg.</summary>
public sealed record ItemProducao
{
    public int IdLoteRecto { get; init; }
    public int IdProduto { get; init; }
    public int IdUnidade { get; init; }
    public decimal QuantDisponivel { get; init; }
    public decimal QuantProduzida { get; init; }
    /// <summary>Peso por unidade do lote (kg) — necessário p/ converter kg consumido → unidades do lote.</summary>
    public decimal PesoLote { get; init; }
    public decimal QtdePerda { get; init; }
    // Exibição (read-only, no GET)
    public int LoteNumero { get; init; }
    public string Produto { get; init; } = "";
    public string Produtor { get; init; } = "";
}

/// <summary>Detalhe da ordem de produção (header + lotes consumidos).</summary>
public sealed record ProducaoDetalhe
{
    public int Id { get; init; }
    public int IdProduto { get; init; }
    public string CodigoProduto { get; init; } = "";
    public string Produto { get; init; } = "";
    public int IdStatus { get; init; }
    public decimal QuantPedida { get; init; }
    public decimal QuantBaixa { get; init; }
    public string DataCadastro { get; init; } = "";
    public string DataBaixa { get; init; } = "";
    public string Observacao { get; init; } = "";
    public IReadOnlyList<ItemProducao> Itens { get; init; } = [];
}

/// <summary>Dados de gravação da baixa de produção (header + lotes a consumir).</summary>
public sealed record ProducaoGravacao
{
    /// <summary>Produto acabado (PA) a produzir.</summary>
    public int IdProduto { get; init; }
    /// <summary>Quantidade que se PRECISA produzir (meta) — dirige a sugestão de consumo.</summary>
    public decimal QuantPedida { get; init; }
    /// <summary>Quantidade que foi REALMENTE produzida — é o que entra no estoque do PA.</summary>
    public decimal QuantBaixa { get; init; }
    public string Observacao { get; init; } = "";
    public IReadOnlyList<ItemProducao> Itens { get; init; } = [];

    /// <summary>Status (rotina 124): 220 Aberto, 221 Produzido/Baixado, 222 Cancelado.</summary>
    public const int StatusAberto = 220;
    public const int StatusProduzido = 221;
    public const int StatusCancelado = 222;
    /// <summary>Natureza de entrada do PA no ledger (código do legado; sem natureza definida nesta base).</summary>
    public const int NaturezaProducao = 524;
}

/// <summary>Critérios da lista de ordens de produção.</summary>
public sealed record ProducaoFiltro(
    string? Termo = null,
    string OrdenarPor = "data",
    bool Descendente = true,
    int Pagina = 1,
    int Tamanho = 50);

public interface IProducaoRepository
{
    Task<PagedResult<ProducaoListItem>> ListarAsync(ProducaoFiltro filtro, CancellationToken ct = default);
    Task<ProducaoDetalhe?> ObterAsync(int id, CancellationToken ct = default);
    /// <summary>Lotes candidatos ao consumo p/ produzir o PA (composição × MP × lotes abertos com saldo).</summary>
    Task<IReadOnlyList<LoteCandidato>> ListarLotesCandidatosAsync(int idProdutoPA, CancellationToken ct = default);
    /// <summary>
    /// Baixa a produção (transação): grava arq_producao(+itens) status Produzido; consome cada lote
    /// (arq_loterectoitens.QtdeSaida += kg/PesoLote; fecha lote 221 quando esgota); entra o PA no estoque
    /// (cad_produtos.QuantEstoque += QuantBaixa + linha em arq_estoque). Retorna o idProducao gerado.
    /// </summary>
    Task<int> BaixarAsync(ProducaoGravacao producao, CancellationToken ct = default);
    /// <summary>
    /// Cancela a O.P. (status → 222) e ESTORNA o que a baixa gerou: devolve o consumo de cada lote
    /// (arq_loterectoitens.QtdeSaida −= QuantProduzida/PesoLote — fiel ao subDelete do legado, que ignora
    /// a perda), reabre o lote (220) se voltar a ter saldo, e reverte o estoque do PA
    /// (cad_produtos.QuantEstoque −= QuantPedida + remove a linha 'OP No: {id}' de arq_estoque).
    /// false = O.P. não encontrada ou já cancelada.
    /// </summary>
    Task<bool> CancelarAsync(int idProducao, CancellationToken ct = default);
}
