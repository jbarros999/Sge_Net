import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface RazoneteLinha {
  data: number;
  historico: string;
  documento: string;
  debito: number;
  credito: number;
  saldo: number;
}

export interface Razonete {
  idConta: number;
  contaCodigo: string;
  contaDescricao: string;
  saldoAnterior: number;
  totalDebito: number;
  totalCredito: number;
  saldoFinal: number;
  linhas: RazoneteLinha[];
}

export interface LanctoContabil {
  id: number; data: number; idContaDeb: number; contaDeb: string;
  idContaCred: number; contaCred: string; historico: string; documento: string; valor: number;
}
export interface LanctoInput {
  idContaDeb: number; idContaCred: number; valor: number; dataLancto: number;
  historico: string; documento: string; idTransContabil: number;
}
export interface BalanceteLinha {
  idConta: number; codigo: string; descricao: string; idNatureza: number;
  saldoAnterior: number; debito: number; credito: number; saldo: number;
}
export interface PlanoContaNo {
  idConta: number; codigo: string; descricao: string; idNatureza: number; nivel: number; saldo: number;
}

/** Contabilidade — razonete, lançamentos manuais, balancete e plano hierárquico. */
@Injectable({ providedIn: 'root' })
export class ContabilService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/contabil`;

  /** Razonete da conta no período (datas em epoch/segundos). */
  razonete(idConta: number, dataInicio: number, dataFim: number): Observable<Razonete> {
    const params = new HttpParams().set('idConta', idConta).set('dataInicio', dataInicio).set('dataFim', dataFim);
    return this.http.get<Razonete>(`${this.base}/razonete`, { params });
  }

  listarLancamentos(dataInicio: number, dataFim: number, idConta = 0): Observable<LanctoContabil[]> {
    const params = new HttpParams().set('dataInicio', dataInicio).set('dataFim', dataFim).set('idConta', idConta);
    return this.http.get<LanctoContabil[]>(`${this.base}/lancamentos`, { params });
  }
  criarLancamento(body: LanctoInput): Observable<{ id: number }> {
    return this.http.post<{ id: number }>(`${this.base}/lancamentos`, body);
  }
  excluirLancamento(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/lancamentos/${id}`);
  }

  balancete(dataInicio: number, dataFim: number): Observable<BalanceteLinha[]> {
    const params = new HttpParams().set('dataInicio', dataInicio).set('dataFim', dataFim);
    return this.http.get<BalanceteLinha[]>(`${this.base}/balancete`, { params });
  }

  planoHierarquico(dataAte: number): Observable<PlanoContaNo[]> {
    return this.http.get<PlanoContaNo[]>(`${this.base}/plano-hierarquico`, { params: new HttpParams().set('dataAte', dataAte) });
  }
}
