import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface SaldoProduto {
  idProduto: number; codigo: string; descricao: string;
  idUnidade: number; unidade: string; quantEstoque: number; custoMedio: number;
}

export interface MovimentoEstoqueItem {
  data: number; documento: string; entrada: number; saida: number;
  saldoAtual: number; custoMedio: number; justificativa: string;
}

export interface MovimentoEstoqueInput {
  operacao: 'entrada' | 'saida' | 'quebra';
  idProduto: number; quantidade: number;
  custoMedio?: number | null; documento?: string; justificativa: string;
}

/** Movimento manual de estoque (rotina 29) — entrada/saída/quebra com justificativa. */
@Injectable({ providedIn: 'root' })
export class EstoqueService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/estoque`;

  saldo(idProduto: number): Observable<SaldoProduto> {
    return this.http.get<SaldoProduto>(`${this.base}/saldo/${idProduto}`);
  }

  movimentos(idProduto: number, limite = 30): Observable<MovimentoEstoqueItem[]> {
    return this.http.get<MovimentoEstoqueItem[]>(`${this.base}/movimentos/${idProduto}`,
      { params: new HttpParams().set('limite', limite) });
  }

  movimentar(input: MovimentoEstoqueInput): Observable<SaldoProduto> {
    return this.http.post<SaldoProduto>(`${this.base}/movimentar`, input);
  }
}
