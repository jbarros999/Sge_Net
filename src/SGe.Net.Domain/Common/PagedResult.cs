namespace SGe.Net.Domain.Common;

/// <summary>Resultado paginado genérico para telas de lista (objLista).</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Itens, int Total, int Pagina, int Tamanho)
{
    public int TotalPaginas => Tamanho > 0 ? (int)Math.Ceiling((double)Total / Tamanho) : 0;
}
