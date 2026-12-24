import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { PagedResult } from './models/paged-result';
import { Conta, ContaListItem } from './models/conta';
import { FiltroLista } from '../shared/sge-lista/sge-lista.types';

/** Acesso a Contas a Receber/Pagar (genérico por ?tipo=receber|pagar). */
@Injectable({ providedIn: 'root' })
export class ContasService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/contas`;

  listar(tipo: string, filtro: FiltroLista): Observable<PagedResult<ContaListItem>> {
    let params = new HttpParams()
      .set('tipo', tipo)
      .set('ordenarPor', filtro.ordenarPor)
      .set('descendente', filtro.descendente)
      .set('pagina', filtro.pagina)
      .set('tamanho', filtro.tamanho);
    const termo = filtro.termo?.trim();
    if (termo) params = params.set('termo', termo);
    for (const [chave, valor] of Object.entries(filtro.filtros ?? {})) {
      params = params.set(`filtros[${chave}]`, valor);
    }
    return this.http.get<PagedResult<ContaListItem>>(this.base, { params });
  }

  obter(tipo: string, id: number): Observable<Conta> {
    return this.http.get<Conta>(`${this.base}/${id}`, { params: new HttpParams().set('tipo', tipo) });
  }

  baixar(tipo: string, idParcela: number, dados: Record<string, unknown>): Observable<void> {
    return this.http.post<void>(`${this.base}/parcelas/${idParcela}/baixar`, dados, {
      params: new HttpParams().set('tipo', tipo),
    });
  }

  /** Estorna uma baixa (apaga a baixa + lançamentos e recalcula a parcela/título). */
  estornarBaixa(tipo: string, idBaixa: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/baixas/${idBaixa}`, {
      params: new HttpParams().set('tipo', tipo),
    });
  }

  /** Cancela o título (só se Pendente, sem baixas). */
  cancelarTitulo(tipo: string, id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`, {
      params: new HttpParams().set('tipo', tipo),
    });
  }

  /** Cria um título avulso (sem pedido). Retorna o id criado. */
  criarAvulso(tipo: string, dados: Record<string, unknown>): Observable<{ id: number }> {
    return this.http.post<{ id: number }>(this.base, dados, { params: new HttpParams().set('tipo', tipo) });
  }
}
