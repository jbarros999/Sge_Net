namespace SGe.Net.Domain.Acessos;

/// <summary>Grupo de acesso (perfil) — parametriza quais telas/ações um conjunto de usuários pode usar.</summary>
public sealed record GrupoAcessoListItem
{
    public int Id { get; init; }
    public string Area { get; init; } = "";
    public string Nome { get; init; } = "";
    public string Descricao { get; init; } = "";
    public bool Ativo { get; init; }
    public int QtdRotinas { get; init; }
    public int QtdUsuarios { get; init; }
}

/// <summary>Cabeçalho do grupo (sem as rotinas).</summary>
public sealed record GrupoAcessoHeader
{
    public int Id { get; init; }
    public string Area { get; init; } = "";
    public string Nome { get; init; } = "";
    public string Descricao { get; init; } = "";
    public int IdStatus { get; init; }
}

/// <summary>Flags de uma rotina dentro de um grupo (espelha cad_grupoacesso_rotina).</summary>
public sealed record GrupoRotinaFlags
{
    public int IdRotina { get; init; }
    public bool Acessar { get; init; }
    public bool Incluir { get; init; }
    public bool Alterar { get; init; }
    public bool Excluir { get; init; }
    public bool Consultar { get; init; }
    public bool Imprimir { get; init; }
}

/// <summary>Payload de gravação de um grupo (cabeçalho + rotinas marcadas).</summary>
public sealed record GrupoAcessoGravacao(
    string Area, string Nome, string Descricao, int IdStatus, IReadOnlyList<GrupoRotinaFlags> Rotinas);

public interface IGrupoAcessoRepository
{
    Task<IReadOnlyList<GrupoAcessoListItem>> ListarAsync(CancellationToken ct = default);
    Task<GrupoAcessoHeader?> ObterAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<GrupoRotinaFlags>> RotinasAsync(int idGrupo, CancellationToken ct = default);
    Task<int> CriarAsync(GrupoAcessoGravacao g, CancellationToken ct = default);
    Task<bool> AtualizarAsync(int id, GrupoAcessoGravacao g, CancellationToken ct = default);
    Task<bool> InativarAsync(int id, CancellationToken ct = default);

    // Atribuição usuário ↔ grupos (cad_usuario_grupoacesso).
    Task<IReadOnlyList<int>> GruposDoUsuarioAsync(int idUsuario, CancellationToken ct = default);
    Task SalvarGruposDoUsuarioAsync(int idUsuario, IReadOnlyList<int> idGrupos, CancellationToken ct = default);
}
