import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { PagedResult } from './models/paged-result';
import { UsuarioDetalhe, UsuarioListItem } from './models/usuario';
import { FiltroLista } from '../shared/sge-lista/sge-lista.types';

/** Acesso à API de Usuários (CRUD de cad_usuarios). */
@Injectable({ providedIn: 'root' })
export class UsuariosService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/usuarios`;

  listar(filtro: FiltroLista): Observable<PagedResult<UsuarioListItem>> {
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
    return this.http.get<PagedResult<UsuarioListItem>>(this.base, { params });
  }

  listarSemEmpresa(filtro: FiltroLista): Observable<PagedResult<UsuarioListItem>> {
    let params = new HttpParams()
      .set('ordenarPor', filtro.ordenarPor)
      .set('descendente', filtro.descendente)
      .set('pagina', filtro.pagina)
      .set('tamanho', filtro.tamanho);
    const termo = filtro.termo?.trim();
    if (termo) params = params.set('termo', termo);
    return this.http.get<PagedResult<UsuarioListItem>>(`${this.base}/sem-empresa`, { params });
  }

  obter(id: number): Observable<UsuarioDetalhe> {
    return this.http.get<UsuarioDetalhe>(`${this.base}/${id}`);
  }

  obterSemEmpresa(id: number): Observable<UsuarioDetalhe> {
    return this.http.get<UsuarioDetalhe>(`${this.base}/sem-empresa/${id}`);
  }

  criar(dados: Record<string, unknown>): Observable<UsuarioDetalhe> {
    return this.http.post<UsuarioDetalhe>(this.base, dados);
  }

  atualizar(id: number, dados: Record<string, unknown>): Observable<UsuarioDetalhe> {
    return this.http.put<UsuarioDetalhe>(`${this.base}/${id}`, dados);
  }

  /** Administradores podem conceder/remover o acesso total de um usuário. */
  definirAcessoTotal(id: number, acessoTotal: boolean): Observable<void> {
    return this.http.patch<void>(`${this.base}/${id}/acesso-total`, { acessoTotal });
  }

  definirEmpresa(id: number, idEmpresa: number): Observable<void> {
    return this.http.patch<void>(`${this.base}/${id}/empresa`, { idEmpresa });
  }

  /** Inativa (soft-delete: idStatus = 82). */
  inativar(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }
}
