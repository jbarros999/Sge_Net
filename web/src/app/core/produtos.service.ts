import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { PagedResult } from './models/paged-result';
import { Produto, ProdutoListItem } from './models/produto';
import { FiltroLista } from '../shared/sge-lista/sge-lista.types';

/** Acesso à API de Produtos (GET /api/produtos, /api/produtos/{id}). */
@Injectable({ providedIn: 'root' })
export class ProdutosService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/produtos`;

  /** Lista paginada com busca incremental e ordenação (alimenta o &lt;sge-lista&gt;). */
  listar(filtro: FiltroLista): Observable<PagedResult<ProdutoListItem>> {
    let params = new HttpParams()
      .set('ordenarPor', filtro.ordenarPor)
      .set('descendente', filtro.descendente)
      .set('pagina', filtro.pagina)
      .set('tamanho', filtro.tamanho);
    const termo = filtro.termo?.trim();
    if (termo) {
      params = params.set('termo', termo);
    }
    for (const [chave, valor] of Object.entries(filtro.filtros ?? {})) {
      params = params.set(`filtros[${chave}]`, valor);
    }
    return this.http.get<PagedResult<ProdutoListItem>>(this.base, { params });
  }

  /** Detalhe completo (alimenta o &lt;sge-ficha&gt;). */
  obter(id: number): Observable<Produto> {
    return this.http.get<Produto>(`${this.base}/${id}`);
  }

  /** Cria o produto (grava cad_produtos + estoque inicial + tabelas de preço). */
  criar(dados: Record<string, unknown>): Observable<Produto> {
    return this.http.post<Produto>(this.base, dados);
  }

  /** Atualiza o produto. */
  atualizar(id: number, dados: Record<string, unknown>): Observable<Produto> {
    return this.http.put<Produto>(`${this.base}/${id}`, dados);
  }

  /** Inativa o produto (soft-delete). */
  inativar(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }
}
