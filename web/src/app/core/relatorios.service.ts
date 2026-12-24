import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { PagedResult } from './models/paged-result';
import { FiltroLista } from '../shared/sge-lista/sge-lista.types';

export interface EstoquePosicao {
  idProduto: number; codigo: string; produto: string;
  quantEstoque: number; precoCusto: number; valorTotal: number;
}
export interface EstoqueMovimento {
  data: number; documento: string; justificativa: string;
  entrada: number; saida: number; saldoAtual: number;
}
export interface BoletimProducao {
  idProducao: number; produto: string; quantPedida: number; quantBaixa: number;
  data: number; status: string; qtdLotes: number;
}

/** Relatórios analíticos (estoque, produção). */
@Injectable({ providedIn: 'root' })
export class RelatoriosService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/relatorios`;

  estoquePosicao(filtro: FiltroLista): Observable<PagedResult<EstoquePosicao>> {
    let params = new HttpParams().set('pagina', filtro.pagina).set('tamanho', filtro.tamanho);
    if (filtro.termo?.trim()) params = params.set('termo', filtro.termo.trim());
    return this.http.get<PagedResult<EstoquePosicao>>(`${this.base}/estoque-posicao`, { params });
  }

  estoqueMovimento(idProduto: number, dataInicio: string, dataFim: string): Observable<EstoqueMovimento[]> {
    const params = new HttpParams().set('idProduto', idProduto).set('dataInicio', dataInicio).set('dataFim', dataFim);
    return this.http.get<EstoqueMovimento[]>(`${this.base}/estoque-movimento`, { params });
  }

  boletimProducao(dataInicio: string, dataFim: string): Observable<BoletimProducao[]> {
    const params = new HttpParams().set('dataInicio', dataInicio).set('dataFim', dataFim);
    return this.http.get<BoletimProducao[]>(`${this.base}/boletim-producao`, { params });
  }
}
