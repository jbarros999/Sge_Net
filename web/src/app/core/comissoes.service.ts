import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

/** Linha da apuração de comissões. */
export interface ApuracaoComissao {
  idVendedor: number;
  vendedor: string;
  qtdPedidos: number;
  totalVendas: number;
  percentual: number;
  comissao: number;
}

/** Resultado da apuração (linhas + totais). */
export interface ApuracaoResultado {
  linhas: ApuracaoComissao[];
  totalVendas: number;
  totalComissao: number;
}

/** Acesso à API de Comissões (apuração — vendas × % do vendedor por período). */
@Injectable({ providedIn: 'root' })
export class ComissoesService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/comissoes`;

  apurar(dataInicio: string, dataFim: string): Observable<ApuracaoResultado> {
    const params = new HttpParams().set('dataInicio', dataInicio).set('dataFim', dataFim);
    return this.http.get<ApuracaoResultado>(`${this.base}/apuracao`, { params });
  }
}
