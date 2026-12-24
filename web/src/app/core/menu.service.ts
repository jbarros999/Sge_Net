import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

/** Rotina (item de menu) — espelha _cad_rotinas: caption + ordem. */
export interface ItemRotinaMenu {
  idRotina: number;
  descricao: string;
  ordem: number;
}

/** Grupo de menu (espelha _cad_telas) com suas rotinas. */
export interface GrupoMenu {
  chave: string;
  descricao: string;
  ordem: number;
  rotinas: ItemRotinaMenu[];
}

/** Estrutura de menu dirigida por dados (_cad_telas + _cad_rotinas). Acessos filtram depois. */
@Injectable({ providedIn: 'root' })
export class MenuService {
  private readonly http = inject(HttpClient);

  grupos(): Observable<GrupoMenu[]> {
    return this.http.get<GrupoMenu[]>(`${environment.apiBaseUrl}/menu/grupos`);
  }
}
