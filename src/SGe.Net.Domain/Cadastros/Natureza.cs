using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Cadastros;

/// <summary>
/// Natureza de operação (cad_naturezas) — subconjunto relevante das 28 colunas.
/// ICMS/ISubst são tinyint(1) (bool direto); Ativo/Estoque/Entrada/Saida/PIS/COFINS são enum('N','S').
/// </summary>
public sealed record Natureza
{
    public int Id { get; init; }
    public int IdUf { get; init; }
    public string Cfop { get; init; } = "";
    public string Nome { get; init; } = "";          // coluna NATUREZA
    public string Observacao { get; init; } = "";
    public string StatusDescricao { get; init; } = "";
    public int Csosn { get; init; }
    public bool Icms { get; init; }
    public bool ISubst { get; init; }
    public bool Ativo { get; init; }
    public bool Estoque { get; init; }
    public bool Entrada { get; init; }
    public bool Saida { get; init; }
    public bool Pis { get; init; }
    public bool Cofins { get; init; }

    // Colunas que dirigem o motor fiscal/contábil (auditoria gap #3/#9), antes não persistidas.
    public int IdTransContabil { get; init; }   // FK cad_transcontabil — dirige a contabilização do pedido/nota
    public int IdNatureza2 { get; init; }        // CFOP2 — segunda natureza da operação
    public bool ControlaRemessa { get; init; }   // CONTROLAREMESSA enum('S','N')
    public bool GeraLote { get; init; }          // GERALOTE enum('N','S') — toca a frente Produção/Lote
    public bool Custo { get; init; }             // afeta Custo
    public bool Result { get; init; }            // afeta Resultado
    public bool CReceber { get; init; }          // gera Conta a Receber
    public bool CPagar { get; init; }            // gera Conta a Pagar

    // Exibição na lista (riscado = Ativo='N').
    public bool Riscado { get; init; }
    public string Cor { get; init; } = "";
}

public interface INaturezaRepository
{
    Task<PagedResult<Natureza>> ListarAsync(CadastroFiltro filtro, CancellationToken ct = default);
    Task<Natureza?> ObterPorIdAsync(int id, CancellationToken ct = default);
    Task<int> CriarAsync(Natureza item, CancellationToken ct = default);
    Task<bool> AtualizarAsync(int id, Natureza item, CancellationToken ct = default);
    /// <summary>Duplicidade: mesmo CFOP + nome.</summary>
    Task<bool> ExisteAsync(string cfop, string nome, int idExcluir, CancellationToken ct = default);
    /// <summary>Inativa (soft-delete): Ativo = 'N'.</summary>
    Task<bool> InativarAsync(int id, CancellationToken ct = default);
}
