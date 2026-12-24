import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { PagedResult } from './models/paged-result';
import { ItemPreco, TabelaPrecoDetalhe, TabelaPrecoListItem } from './models/tabela-preco';
import { FiltroLista } from '../shared/sge-lista/sge-lista.types';

/** Acesso à API de Tabelas de Preço (tab_tabprecos + tab_tabprecositens). */
@Injectable({ providedIn: 'root' })
export class TabelasPrecoService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/tabelas-preco`;

  listar(filtro: FiltroLista): Observable<PagedResult<TabelaPrecoListItem>> {
    let params = new HttpParams()
      .set('ordenarPor', filtro.ordenarPor)
      .set('descendente', filtro.descendente)
      .set('pagina', filtro.pagina)
      .set('tamanho', filtro.tamanho);
    const termo = filtro.termo?.trim();
    if (termo) params = params.set('termo', termo);
    for (const [chave, valor] of Object.entries(filtro.filtros ?? {})) {
      params = params.set(`filtros[${chave}]`, valor);
    }
    return this.http.get<PagedResult<TabelaPrecoListItem>>(this.base, { params });
  }

  obter(id: number): Observable<TabelaPrecoDetalhe> {
    return this.http.get<TabelaPrecoDetalhe>(`${this.base}/${id}`);
  }

  /** Produtos de uma categoria como itens-base (CustoMedio/PrecoVenda do produto). */
  produtosCategoria(idCategoria: number): Observable<ItemPreco[]> {
    return this.http.get<ItemPreco[]>(`${this.base}/produtos-categoria/${idCategoria}`);
  }

  criar(dados: Record<string, unknown>): Observable<TabelaPrecoDetalhe> {
    return this.http.post<TabelaPrecoDetalhe>(this.base, dados);
  }

  atualizar(id: number, dados: Record<string, unknown>): Observable<TabelaPrecoDetalhe> {
    return this.http.put<TabelaPrecoDetalhe>(`${this.base}/${id}`, dados);
  }

  inativar(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }
}
