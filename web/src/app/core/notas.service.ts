import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { PagedResult } from './models/paged-result';
import { Nota, NotaListItem, NfeLoteResultado, NfeResultado } from './models/nota';
import { FiltroLista } from '../shared/sge-lista/sge-lista.types';

/** Acesso a Notas Fiscais (consulta + cancelar). Geração é no Confirmar do pedido. */
@Injectable({ providedIn: 'root' })
export class NotasService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/notas`;

  listar(filtro: FiltroLista): Observable<PagedResult<NotaListItem>> {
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
    return this.http.get<PagedResult<NotaListItem>>(this.base, { params });
  }

  obter(id: number): Observable<Nota> {
    return this.http.get<Nota>(`${this.base}/${id}`);
  }

  /** Cancela a nota (status Cancelada) + estorna financeiro e estoque. */
  cancelar(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }

  /** Transmite a NF-e (gera chave + XML → SEFAZ/stub → grava autorização). */
  transmitir(id: number): Observable<NfeResultado> {
    return this.http.post<NfeResultado>(`${this.base}/${id}/transmitir`, {});
  }

  transmitirLote(ids: number[]): Observable<NfeLoteResultado[]> {
    return this.http.post<NfeLoteResultado[]>(`${this.base}/transmitir-lote`, { ids });
  }

  /** Emite nota referenciada (complementar | ajuste | devolucao) a partir desta. Retorna o id da nova. */
  referenciar(id: number, body: { tipo: string; valor?: number; cfop?: string; observacao?: string }): Observable<{ id: number }> {
    return this.http.post<{ id: number }>(`${this.base}/${id}/referenciar`, body);
  }

  /** Cancela a NF-e (evento) + estorno. Justificativa ≥ 15 caracteres. */
  cancelarNfe(id: number, justificativa: string): Observable<void> {
    return this.http.post<void>(`${this.base}/${id}/cancelar-nfe`, { justificativa });
  }

  /** Baixa o XML da NF-e como arquivo. */
  baixarXml(id: number): Observable<Blob> {
    return this.http.get(`${this.base}/${id}/xml`, { responseType: 'blob' });
  }

  /** Gera o DANFE (PDF) da nota. */
  baixarDanfe(id: number): Observable<Blob> {
    return this.http.get(`${this.base}/${id}/danfe`, { responseType: 'blob' });
  }
}
