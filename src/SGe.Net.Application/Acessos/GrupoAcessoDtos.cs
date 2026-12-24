namespace SGe.Net.Application.Acessos;

/// <summary>Rotina (tela) dentro da grade de edição de um grupo, com os 6 flags atuais do grupo.</summary>
public sealed record RotinaFlagDto(
    int IdRotina, string Descricao, int Ordem,
    bool Acessar, bool Incluir, bool Alterar, bool Excluir, bool Consultar, bool Imprimir);

/// <summary>Tela (grupo do menu) com suas rotinas — agrupador visual da grade.</summary>
public sealed record TelaGradeDto(string Chave, string Descricao, int Ordem, IReadOnlyList<RotinaFlagDto> Rotinas);

/// <summary>Grade de edição de um grupo de acesso: cabeçalho + telas → rotinas → flags.</summary>
public sealed record GrupoAcessoGradeDto(
    int Id, string Area, string Nome, string Descricao, int IdStatus, IReadOnlyList<TelaGradeDto> Telas);

/// <summary>Entrada de criação/edição de um grupo (cabeçalho + flags por rotina).</summary>
public sealed record GrupoAcessoInputDto(
    string Area, string Nome, string Descricao, int IdStatus, IReadOnlyList<RotinaFlagInputDto> Rotinas);

public sealed record RotinaFlagInputDto(
    int IdRotina, bool Acessar, bool Incluir, bool Alterar, bool Excluir, bool Consultar, bool Imprimir);

/// <summary>Atribuição de grupos a um usuário.</summary>
public sealed record SalvarGruposUsuarioRequest(IReadOnlyList<int> IdGrupos);
