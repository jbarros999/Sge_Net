import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { PagedResult } from './models/paged-result';
import { CorrentistaDetalhe, CorrentistaListItem } from './models/correntista';
import { FiltroLista } from '../shared/sge-lista/sge-lista.types';

/** Acesso à API de Correntistas (CRUD de cad_correntistas + endereços/contatos). */
@Injectable({ providedIn: 'root' })
export class CorrentistasService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/correntistas`;

  listar(filtro: FiltroLista): Observable<PagedResult<CorrentistaListItem>> {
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
    return this.http.get<PagedResult<CorrentistaListItem>>(this.base, { params });
  }

  obter(id: number): Observable<CorrentistaDetalhe> {
    return this.http.get<CorrentistaDetalhe>(`${this.base}/${id}`);
  }

  criar(dados: Record<string, unknown>): Observable<CorrentistaDetalhe> {
    return this.http.post<CorrentistaDetalhe>(this.base, dados);
  }

  atualizar(id: number, dados: Record<string, unknown>): Observable<CorrentistaDetalhe> {
    return this.http.put<CorrentistaDetalhe>(`${this.base}/${id}`, dados);
  }

  /** Inativa (soft-delete: idStatus = 122). */
  inativar(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }
}
