import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { PagedResult } from './models/paged-result';
import { LoteDetalhe, LoteListItem, LoteResumoItem } from './models/lote';
import { FiltroLista } from '../shared/sge-lista/sge-lista.types';

/** Acesso à API de Lotes (recebimento de MP: arq_loterecto + arq_loterectoitens). */
@Injectable({ providedIn: 'root' })
export class LotesService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/lotes`;

  /** Mestre: resumo agrupado por número de lote. */
  listarResumo(filtro: FiltroLista): Observable<PagedResult<LoteResumoItem>> {
    let params = new HttpParams()
      .set('descendente', filtro.descendente)
      .set('pagina', filtro.pagina)
      .set('tamanho', filtro.tamanho);
    const termo = filtro.termo?.trim();
    if (termo) params = params.set('termo', termo);
    for (const [chave, valor] of Object.entries(filtro.filtros ?? {})) {
      params = params.set(`filtros[${chave}]`, valor);
    }
    return this.http.get<PagedResult<LoteResumoItem>>(this.base, { params });
  }

  /** Detalhe: entregas (registros arq_loterecto) de um número de lote. */
  listarPorNumero(numero: number): Observable<PagedResult<LoteListItem>> {
    return this.http.get<PagedResult<LoteListItem>>(`${this.base}/numero/${numero}`);
  }

  obter(id: number): Observable<LoteDetalhe> {
    return this.http.get<LoteDetalhe>(`${this.base}/${id}`);
  }

  criar(dados: Record<string, unknown>): Observable<LoteDetalhe> {
    return this.http.post<LoteDetalhe>(this.base, dados);
  }

  atualizar(id: number, dados: Record<string, unknown>): Observable<LoteDetalhe> {
    return this.http.put<LoteDetalhe>(`${this.base}/${id}`, dados);
  }

  /** Cancela o lote (idStatus = 222). */
  cancelar(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }
}
