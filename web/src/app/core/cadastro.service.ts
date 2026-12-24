import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { PagedResult } from './models/paged-result';
import { FiltroLista } from '../shared/sge-lista/sge-lista.types';

type Registro = Record<string, unknown>;

/**
 * CRUD genérico para os cadastros auxiliares. O endpoint (por tabela) vem do registro
 * de configs — o backend continua por tabela; aqui só reaproveitamos o transporte.
 */
@Injectable({ providedIn: 'root' })
export class CadastroService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiBaseUrl;

  listar(endpoint: string, filtro: FiltroLista): Observable<PagedResult<Registro>> {
    let params = new HttpParams()
      .set('ordenarPor', filtro.ordenarPor)
      .set('descendente', filtro.descendente)
      .set('pagina', filtro.pagina)
      .set('tamanho', filtro.tamanho);
    if (filtro.termo?.trim()) params = params.set('termo', filtro.termo.trim());
    return this.http.get<PagedResult<Registro>>(`${this.base}/${endpoint}`, { params });
  }

  obter(endpoint: string, id: number): Observable<Registro> {
    return this.http.get<Registro>(`${this.base}/${endpoint}/${id}`);
  }

  criar(endpoint: string, dados: Registro): Observable<Registro> {
    return this.http.post<Registro>(`${this.base}/${endpoint}`, dados);
  }

  atualizar(endpoint: string, id: number, dados: Registro): Observable<Registro> {
    return this.http.put<Registro>(`${this.base}/${endpoint}/${id}`, dados);
  }

  inativar(endpoint: string, id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/${endpoint}/${id}`);
  }
}
