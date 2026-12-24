import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { PagedResult } from './models/paged-result';
import { Pedido, PedidoListItem } from './models/pedido';
import { FiltroLista } from '../shared/sge-lista/sge-lista.types';

/** Resultado da confirmação de um pedido no lote. */
export interface ResultadoLote { id: number; ok: boolean; erros: string[]; }

/** Acesso à API de Pedidos (Saída/Entrada). Cálculo fiscal no servidor (calcular = preview). */
@Injectable({ providedIn: 'root' })
export class PedidosService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/pedidos`;

  listar(tipo: string, filtro: FiltroLista): Observable<PagedResult<PedidoListItem>> {
    let params = new HttpParams()
      .set('tipo', tipo)
      .set('ordenarPor', filtro.ordenarPor)
      .set('descendente', filtro.descendente)
      .set('pagina', filtro.pagina)
      .set('tamanho', filtro.tamanho);
    const termo = filtro.termo?.trim();
    if (termo) params = params.set('termo', termo);
    // Filtro por coluna (FilterBar) → filtros[<chave>]=valor (binda em Dictionary no ASP.NET).
    for (const [chave, valor] of Object.entries(filtro.filtros ?? {})) {
      params = params.set(`filtros[${chave}]`, valor);
    }
    return this.http.get<PagedResult<PedidoListItem>>(this.base, { params });
  }

  obter(id: number): Observable<Pedido> {
    return this.http.get<Pedido>(`${this.base}/${id}`);
  }

  /** Preview: calcula fiscal + totais sem gravar. */
  calcular(dados: Record<string, unknown>): Observable<Pedido> {
    return this.http.post<Pedido>(`${this.base}/calcular`, dados);
  }

  criar(dados: Record<string, unknown>): Observable<Pedido> {
    return this.http.post<Pedido>(this.base, dados);
  }

  atualizar(id: number, dados: Record<string, unknown>): Observable<Pedido> {
    return this.http.put<Pedido>(`${this.base}/${id}`, dados);
  }

  /** Confirma o pedido e gera a conta a receber/pagar. */
  confirmar(id: number): Observable<Pedido> {
    return this.http.post<Pedido>(`${this.base}/${id}/confirmar`, {});
  }

  /** Confirma vários pedidos marcados na lista. Retorna um resultado por pedido (ok/erros). */
  confirmarLote(ids: number[]): Observable<ResultadoLote[]> {
    return this.http.post<ResultadoLote[]>(`${this.base}/confirmar-lote`, { ids });
  }

  /** Reabre um pedido Confirmado (→ Aberto), estornando os efeitos do Confirmar. */
  reabrir(id: number): Observable<Pedido> {
    return this.http.post<Pedido>(`${this.base}/${id}/reabrir`, {});
  }

  /** Cancela (idStatus = cancelado da rotina). */
  cancelar(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }
}
