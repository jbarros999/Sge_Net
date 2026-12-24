import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { PagedResult } from './models/paged-result';
import { LoteCandidato, ProducaoDetalhe, ProducaoListItem } from './models/producao';
import { FiltroLista } from '../shared/sge-lista/sge-lista.types';

/** Acesso à API de Produção (Baixa: arq_producao + arq_producaoitens + consumo de lotes + estoque). */
@Injectable({ providedIn: 'root' })
export class ProducoesService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/producoes`;

  listar(filtro: FiltroLista): Observable<PagedResult<ProducaoListItem>> {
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
    return this.http.get<PagedResult<ProducaoListItem>>(this.base, { params });
  }

  obter(id: number): Observable<ProducaoDetalhe> {
    return this.http.get<ProducaoDetalhe>(`${this.base}/${id}`);
  }

  /** Lotes candidatos ao consumo p/ produzir o produto acabado. */
  lotesCandidatos(idProduto: number): Observable<LoteCandidato[]> {
    return this.http.get<LoteCandidato[]>(`${this.base}/lotes-candidatos/${idProduto}`);
  }

  baixar(dados: Record<string, unknown>): Observable<ProducaoDetalhe> {
    return this.http.post<ProducaoDetalhe>(this.base, dados);
  }

  /** Cancela a O.P. (status 222) e estorna o consumo dos lotes + o estoque do produto acabado. */
  cancelar(id: number): Observable<void> {
    return this.http.post<void>(`${this.base}/${id}/cancelar`, {});
  }
}
