namespace SGe.Net.Domain.Common;

/// <summary>Critérios de consulta para cadastros auxiliares (objLista genérico: filtro + sort + paginação).</summary>
public sealed record CadastroFiltro(
    string? Termo = null,
    string OrdenarPor = "descricao",
    bool Descendente = false,
    int Pagina = 1,
    int Tamanho = 50);
