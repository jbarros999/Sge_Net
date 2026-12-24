import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { PagedResult } from './models/paged-result';
import { ComposicaoDetalhe, ComposicaoListItem } from './models/composicao';
import { FiltroLista } from '../shared/sge-lista/sge-lista.types';

/** Acesso à API de Composições (BOM/receita: arq_composicao + arq_composicaoitens). */
@Injectable({ providedIn: 'root' })
export class ComposicoesService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/composicoes`;

  listar(filtro: FiltroLista): Observable<PagedResult<ComposicaoListItem>> {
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
    return this.http.get<PagedResult<ComposicaoListItem>>(this.base, { params });
  }

  obter(id: number): Observable<ComposicaoDetalhe> {
    return this.http.get<ComposicaoDetalhe>(`${this.base}/${id}`);
  }

  criar(dados: Record<string, unknown>): Observable<ComposicaoDetalhe> {
    return this.http.post<ComposicaoDetalhe>(this.base, dados);
  }

  atualizar(id: number, dados: Record<string, unknown>): Observable<ComposicaoDetalhe> {
    return this.http.put<ComposicaoDetalhe>(`${this.base}/${id}`, dados);
  }

  /** Exclui a composição (hard delete — arq_composicao não tem status). */
  excluir(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }
}
