import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface ContasResumo {
  vencidoValor: number; vencidoQtd: number;
  hojeValor: number; hojeQtd: number;
  prox7Valor: number; prox7Qtd: number;
  prox30Valor: number; prox30Qtd: number;
  abertoTotal: number; abertoQtd: number;
}
export interface ChequesResumo {
  pendentesQtd: number; pendentesValor: number;
  vencidosQtd: number; vencidosValor: number;
  prox30Qtd: number; prox30Valor: number;
}
export interface EstoqueCriticoItem { codigo: string; descricao: string; saldo: number; minimo: number; }
export interface EstoqueResumo {
  zerados: number; abaixoMinimo: number; negativos: number; valorPosicao: number; itens: EstoqueCriticoItem[];
}
export interface VendasResumo {
  abertosQtd: number; abertosValor: number;
  faturadosMesQtd: number; faturadosMesValor: number; pedidosMesQtd: number;
  lotesMesQtd: number; lotesMesValor: number; lotesAbertosQtd: number;
}
export interface DashboardResumo {
  mesReferencia: string;
  // Blocos vêm nulos quando o usuário não tem permissão na área (o backend nem calcula).
  receber?: ContasResumo | null; pagar?: ContasResumo | null;
  cheques?: ChequesResumo | null; estoque?: EstoqueResumo | null; vendas?: VendasResumo | null;
}

/** Resumo da Área de Trabalho (home) — tela nova, dados reais. */
@Injectable({ providedIn: 'root' })
export class DashboardService {
  private readonly http = inject(HttpClient);
  resumo(): Observable<DashboardResumo> {
    return this.http.get<DashboardResumo>(`${environment.apiBaseUrl}/dashboard`);
  }
}
