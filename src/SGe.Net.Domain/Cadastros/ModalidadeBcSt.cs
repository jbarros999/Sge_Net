using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Cadastros;

/// <summary>Modalidade de determinação da BC do ICMS-ST (tab_modbcst). Tabela auxiliar simples.</summary>
public sealed record ModalidadeBcSt(int Id, string Descricao);

public interface IModalidadeBcStRepository
{
    Task<PagedResult<ModalidadeBcSt>> ListarAsync(CadastroFiltro filtro, CancellationToken ct = default);
    Task<ModalidadeBcSt?> ObterPorIdAsync(int id, CancellationToken ct = default);
    Task<int> CriarAsync(ModalidadeBcSt item, CancellationToken ct = default);
    Task<bool> AtualizarAsync(int id, ModalidadeBcSt item, CancellationToken ct = default);
    /// <summary>Já existe modalidade com esta descrição? (idempotência — exclui o próprio id na edição).</summary>
    Task<bool> DescricaoExisteAsync(string descricao, int idExcluir, CancellationToken ct = default);
}
