import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environments/environment';

export interface Usuario {
  id: number;
  login: string;
  idEmpresa: number;
}

export interface EmpresaLoginOpcao {
  id: number;
  razaoSocial: string;
}

export interface Permissao {
  idRotina: number;
  acessar: boolean;
  incluir: boolean;
  alterar: boolean;
  excluir: boolean;
  consultar: boolean;
  imprimir: boolean;
}

interface LoginResponse {
  token: string;
  usuario: Usuario;
  acessoTotal: boolean;
  permissoes: Permissao[];
}

interface SessaoArmazenada {
  usuario: Usuario;
  acessoTotal: boolean;
  permissoes: Permissao[];
}

const CHAVE_TOKEN = 'sge_token';
const CHAVE_SESSAO = 'sge_sessao';

/**
 * Autenticação no front: guarda o JWT + usuário + permissões (localStorage), expõe helpers
 * de permissão (acessoTotal = libera tudo; telas sem rotina não são gateáveis → liberadas).
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/auth`;

  private readonly _token = signal<string | null>(localStorage.getItem(CHAVE_TOKEN));
  private readonly _usuario = signal<Usuario | null>(null);
  private readonly _acessoTotal = signal(false);
  private readonly _permissoes = signal<Map<number, Permissao>>(new Map());

  readonly usuario = this._usuario.asReadonly();
  readonly autenticado = computed(() => this._token() !== null);
  /** Admin (cad_usuarios.AcessoTotal): vê tudo, inclusive itens de menu admin-only. */
  readonly acessoTotal = this._acessoTotal.asReadonly();

  constructor() {
    this.restaurarSessao();
  }

  get token(): string | null {
    return this._token();
  }

  login(login: string, senha: string, idEmpresa: number): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${this.base}/login`, { login, senha, idEmpresa }).pipe(
      tap((r) => this.guardarSessao(r)),
    );
  }

  alterarSenha(senhaAtual: string, novaSenha: string, confirmarNovaSenha: string): Observable<void> {
    return this.http.post<void>(`${this.base}/alterar-senha`, {
      senhaAtual,
      novaSenha,
      confirmarNovaSenha,
    });
  }

  logout(): void {
    localStorage.removeItem(CHAVE_TOKEN);
    localStorage.removeItem(CHAVE_SESSAO);
    this._token.set(null);
    this._usuario.set(null);
    this._acessoTotal.set(false);
    this._permissoes.set(new Map());
  }

  // --- Permissões (idRotina ausente = tela não-gateável → liberada) ---
  podeAcessar(idRotina?: number): boolean { return this.verifica(idRotina, (p) => p.acessar); }
  podeIncluir(idRotina?: number): boolean { return this.verifica(idRotina, (p) => p.incluir); }
  podeAlterar(idRotina?: number): boolean { return this.verifica(idRotina, (p) => p.alterar); }
  podeExcluir(idRotina?: number): boolean { return this.verifica(idRotina, (p) => p.excluir); }

  private verifica(idRotina: number | undefined, sel: (p: Permissao) => boolean): boolean {
    if (this._acessoTotal()) return true;
    if (idRotina == null) return true;
    const p = this._permissoes().get(idRotina);
    return p ? sel(p) : false;
  }

  private guardarSessao(r: LoginResponse): void {
    localStorage.setItem(CHAVE_TOKEN, r.token);
    localStorage.setItem(CHAVE_SESSAO, JSON.stringify({
      usuario: r.usuario, acessoTotal: r.acessoTotal, permissoes: r.permissoes,
    } satisfies SessaoArmazenada));
    this.aplicar(r.token, r.usuario, r.acessoTotal, r.permissoes);
  }

  private restaurarSessao(): void {
    const token = localStorage.getItem(CHAVE_TOKEN);
    const sessao = localStorage.getItem(CHAVE_SESSAO);
    if (!token || !sessao) return;
    try {
      const s = JSON.parse(sessao) as SessaoArmazenada;
      if (!Number.isInteger(s.usuario?.idEmpresa) || s.usuario.idEmpresa <= 0) {
        this.logout();
        return;
      }
      this.aplicar(token, s.usuario, s.acessoTotal, s.permissoes);
    } catch {
      this.logout();
    }
  }

  private aplicar(token: string, usuario: Usuario, acessoTotal: boolean, permissoes: Permissao[]): void {
    this._token.set(token);
    this._usuario.set(usuario);
    this._acessoTotal.set(acessoTotal);
    this._permissoes.set(new Map(permissoes.map((p) => [p.idRotina, p])));
  }
}
