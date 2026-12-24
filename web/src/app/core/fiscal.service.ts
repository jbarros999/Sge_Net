import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

/** Linha do detalhe por CFOP da apuração. */
export interface LinhaResumoCfop {
  grupo: string;
  cfop: string;
  entrada: boolean;
  valorContabil: number;
  baseCalc: number;
  valor: number;
  isentas: number;
  outras: number;
}

/** Apuração de um tributo (ICMS ou IPI). */
export interface ApuracaoTributo {
  totalEntradas: number;
  totalSaidas: number;
  outrosDebitos: number;
  estornoCreditos: number;
  subTotalDebito: number;
  outrosCreditos: number;
  estornoDebitos: number;
  saldoCredorAnterior: number;
  subTotalCredito: number;
  totalCredito: number;
  saldoDevedor: number;
  impostoRecolher: number;
  saldoCredorApurado: number;
  ehSaldoCredor: boolean;
  linhas: LinhaResumoCfop[];
}

/** Resultado da apuração fiscal (ICMS + IPI no período). */
export interface ApuracaoFiscalResultado {
  icms: ApuracaoTributo;
  ipi: ApuracaoTributo;
  dataInicio: string;
  dataFim: string;
}

/** Acesso à API de apuração fiscal (ICMS/IPI a partir do livro fiscal). */
@Injectable({ providedIn: 'root' })
export class FiscalService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/fiscal`;

  apurar(dataInicio: string, dataFim: string): Observable<ApuracaoFiscalResultado> {
    const params = new HttpParams().set('dataInicio', dataInicio).set('dataFim', dataFim);
    return this.http.get<ApuracaoFiscalResultado>(`${this.base}/apuracao`, { params });
  }
}
