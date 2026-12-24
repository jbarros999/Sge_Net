import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { PagedResult } from './models/paged-result';
import { FiltroLista } from '../shared/sge-lista/sge-lista.types';

export interface EntradaListItem {
  id: number; fornecedor: string; docto: number; data: number; totalPedido: number; confirmada: boolean; ativa: boolean;
  statusDescricao: string;
}
export interface ItemEntrada {
  idProduto: number; idUnidade: number; descrNotaFiscal: string; quantidade: number; precoUnitario: number;
  desconto: number; totalProduto: number; icmsAliquota: number; icmsBaseCalc: number; icmsValor: number;
  codigoProduto: string; produto: string;
}
export interface VencimentoEntrada { parcela: number; dataVencto: string; valor: number; }
export interface EntradaDetalhe {
  id: number; idFornecedor: number; fornecedor: string; idNatureza: number; idTransp: number; idFormaPagto: number;
  docto: number; dataPedido: string; prazoPagto: string; frete: number; seguro: number; despesas: number;
  desconto: number; ipiValor: number; totalProduto: number; totalPedido: number; observacao: string;
  idStatus: number; confirmada: boolean; itens: ItemEntrada[]; vencimentos: VencimentoEntrada[];
}

/** Acesso à API de NF de Fornecedor (arq_entradas — entrada de compra; Confirmar dá entrada no estoque). */
@Injectable({ providedIn: 'root' })
export class EntradasService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/entradas`;

  listar(filtro: FiltroLista): Observable<PagedResult<EntradaListItem>> {
    let params = new HttpParams()
      .set('ordenarPor', filtro.ordenarPor).set('descendente', filtro.descendente)
      .set('pagina', filtro.pagina).set('tamanho', filtro.tamanho);
    if (filtro.termo?.trim()) params = params.set('termo', filtro.termo.trim());
    for (const [chave, valor] of Object.entries(filtro.filtros ?? {})) {
      params = params.set(`filtros[${chave}]`, valor);
    }
    return this.http.get<PagedResult<EntradaListItem>>(this.base, { params });
  }

  obter(id: number): Observable<EntradaDetalhe> { return this.http.get<EntradaDetalhe>(`${this.base}/${id}`); }
  criar(dados: Record<string, unknown>): Observable<EntradaDetalhe> { return this.http.post<EntradaDetalhe>(this.base, dados); }
  atualizar(id: number, dados: Record<string, unknown>): Observable<EntradaDetalhe> { return this.http.put<EntradaDetalhe>(`${this.base}/${id}`, dados); }
  confirmar(id: number): Observable<EntradaDetalhe> { return this.http.post<EntradaDetalhe>(`${this.base}/${id}/confirmar`, {}); }
  cancelar(id: number): Observable<void> { return this.http.delete<void>(`${this.base}/${id}`); }
}
