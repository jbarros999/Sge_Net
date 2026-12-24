import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { PagedResult } from './models/paged-result';
import { FiltroLista } from '../shared/sge-lista/sge-lista.types';

export interface ChequeListItem {
  id: number; idStatus: number; temBaixaContabil: boolean;
  pedidoOrigem: string; numeroCheque: string; banco: string; emitente: string; valor: number;
  dataVencimento: number; statusDescricao: string;
}

/** Acesso à API de Cheques (arq_cheques — controle por status, rotina 75). */
@Injectable({ providedIn: 'root' })
export class ChequesService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/cheques`;

  listar(filtro: FiltroLista, idStatus?: number): Observable<PagedResult<ChequeListItem>> {
    let params = new HttpParams()
      .set('ordenarPor', filtro.ordenarPor).set('descendente', filtro.descendente)
      .set('pagina', filtro.pagina).set('tamanho', filtro.tamanho);
    if (filtro.termo?.trim()) params = params.set('termo', filtro.termo.trim());
    if (idStatus) params = params.set('idStatus', idStatus);
    for (const [chave, valor] of Object.entries(filtro.filtros ?? {})) {
      params = params.set(`filtros[${chave}]`, valor);
    }
    return this.http.get<PagedResult<ChequeListItem>>(this.base, { params });
  }

  obter(id: number): Observable<Record<string, unknown>> { return this.http.get<Record<string, unknown>>(`${this.base}/${id}`); }
  criar(dados: Record<string, unknown>): Observable<Record<string, unknown>> { return this.http.post<Record<string, unknown>>(this.base, dados); }
  atualizar(id: number, dados: Record<string, unknown>): Observable<Record<string, unknown>> { return this.http.put<Record<string, unknown>>(`${this.base}/${id}`, dados); }
  liquidarLote(ids: number[], dataCompensacao: number): Observable<void> {
    return this.http.post<void>(`${this.base}/liquidar-lote`, { ids, dataCompensacao });
  }
}
