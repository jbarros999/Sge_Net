import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface GrupoAcessoListItem {
  id: number; area: string; nome: string; descricao: string;
  ativo: boolean; qtdRotinas: number; qtdUsuarios: number;
}
export interface RotinaFlag {
  idRotina: number; descricao: string; ordem: number;
  acessar: boolean; incluir: boolean; alterar: boolean; excluir: boolean; consultar: boolean; imprimir: boolean;
}
export interface TelaGrade { chave: string; descricao: string; ordem: number; rotinas: RotinaFlag[]; }
export interface GrupoAcessoGrade {
  id: number; area: string; nome: string; descricao: string; idStatus: number; telas: TelaGrade[];
}
export interface GrupoAcessoInput {
  area: string; nome: string; descricao: string; idStatus: number;
  rotinas: { idRotina: number; acessar: boolean; incluir: boolean; alterar: boolean; excluir: boolean; consultar: boolean; imprimir: boolean }[];
}

/** Grupos de acesso (perfis) + associação usuário↔grupos. Admin-only no backend. */
@Injectable({ providedIn: 'root' })
export class GruposAcessoService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/grupos-acesso`;

  listar(): Observable<GrupoAcessoListItem[]> { return this.http.get<GrupoAcessoListItem[]>(this.base); }
  grade(id: number): Observable<GrupoAcessoGrade> { return this.http.get<GrupoAcessoGrade>(`${this.base}/${id}/grade`); }
  criar(input: GrupoAcessoInput): Observable<number> { return this.http.post<number>(this.base, input); }
  atualizar(id: number, input: GrupoAcessoInput): Observable<void> { return this.http.put<void>(`${this.base}/${id}`, input); }
  inativar(id: number): Observable<void> { return this.http.delete<void>(`${this.base}/${id}`); }

  gruposDoUsuario(idUsuario: number): Observable<number[]> { return this.http.get<number[]>(`${this.base}/usuario/${idUsuario}`); }
  salvarGruposDoUsuario(idUsuario: number, idGrupos: number[]): Observable<void> {
    return this.http.put<void>(`${this.base}/usuario/${idUsuario}`, { idGrupos });
  }
}
