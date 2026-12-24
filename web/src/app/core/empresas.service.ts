import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { PagedResult } from './models/paged-result';
import { FiltroLista } from '../shared/sge-lista/sge-lista.types';
import { EmpresaLoginOpcao } from './auth.service';

export interface EmpresaListItem {
  id: number; codigo: string; razaoSocial: string; nomeFantasia: string; cnpjCpf: string; crt: number;
  statusDescricao: string;
}

/** Acesso à API de Empresas/Emitentes (cad_empresas — identidade + fiscal + SMTP). */
@Injectable({ providedIn: 'root' })
export class EmpresasService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/empresas`;

  opcoesLogin(): Observable<EmpresaLoginOpcao[]> {
    return this.http.get<EmpresaLoginOpcao[]>(`${environment.apiBaseUrl}/auth/empresas`);
  }

  opcoesAdministracao(): Observable<EmpresaLoginOpcao[]> {
    return this.http.get<EmpresaLoginOpcao[]>(`${this.base}/opcoes`);
  }

  listar(filtro: FiltroLista): Observable<PagedResult<EmpresaListItem>> {
    let params = new HttpParams()
      .set('ordenarPor', filtro.ordenarPor).set('descendente', filtro.descendente)
      .set('pagina', filtro.pagina).set('tamanho', filtro.tamanho);
    if (filtro.termo?.trim()) params = params.set('termo', filtro.termo.trim());
    for (const [chave, valor] of Object.entries(filtro.filtros ?? {})) {
      params = params.set(`filtros[${chave}]`, valor);
    }
    return this.http.get<PagedResult<EmpresaListItem>>(this.base, { params });
  }

  obter(id: number): Observable<Record<string, unknown>> {
    return this.http.get<Record<string, unknown>>(`${this.base}/${id}`);
  }

  criar(dados: Record<string, unknown>): Observable<Record<string, unknown>> {
    return this.http.post<Record<string, unknown>>(this.base, dados);
  }

  atualizar(id: number, dados: Record<string, unknown>): Observable<Record<string, unknown>> {
    return this.http.put<Record<string, unknown>>(`${this.base}/${id}`, dados);
  }
}
