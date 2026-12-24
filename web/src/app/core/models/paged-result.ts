/** Espelha SGe.Net.Domain.Common.PagedResult&lt;T&gt; (JSON camelCase). */
export interface PagedResult<T> {
  itens: T[];
  total: number;
  pagina: number;
  tamanho: number;
  totalPaginas: number;
}
