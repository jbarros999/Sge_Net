import { Component, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, RouterOutlet, RouterLink, RouterLinkActive, Router } from '@angular/router';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatListModule } from '@angular/material/list';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatTooltipModule } from '@angular/material/tooltip';
import { catchError, filter, map, of, startWith, switchMap } from 'rxjs';
import { AuthService } from './core/auth.service';
import { GrupoMenu, MenuService } from './core/menu.service';
import { ItemMenu, ITENS_SEM_ROTINA, TELAS_POR_ROTINA } from './core/menu-itens';

interface GrupoRenderizado {
  titulo: string;
  itens: ItemMenu[];
}

@Component({
  selector: 'app-shell',
  imports: [
    RouterOutlet, RouterLink, RouterLinkActive,
    MatToolbarModule, MatIconModule, MatButtonModule, MatSidenavModule, MatListModule,
    MatExpansionModule, MatTooltipModule,
  ],
  templateUrl: './app-shell.html',
  styleUrl: './app.scss',
})
export class AppShell {
  private readonly auth = inject(AuthService);
  private readonly menu = inject(MenuService);
  private readonly router = inject(Router);

  protected readonly titulo = 'SGe.Net';
  protected readonly menuAberto = signal(true);
  protected readonly usuario = this.auth.usuario;

  private readonly urlAtual = toSignal(
    this.router.events.pipe(
      filter((e): e is NavigationEnd => e instanceof NavigationEnd),
      map((e) => e.urlAfterRedirects),
      startWith(this.router.url),
    ),
    { initialValue: this.router.url },
  );

  private readonly gruposPadrao: GrupoMenu[] = [
    { chave: 'Cadastros', descricao: 'Cadastros', ordem: 1, rotinas: [] },
    { chave: 'Tabelas', descricao: 'Tabelas', ordem: 5, rotinas: [] },
  ];

  protected readonly grupos = toSignal(
    toObservable(this.auth.autenticado).pipe(
      switchMap((ok) =>
        ok ? this.menu.grupos().pipe(catchError(() => of(this.gruposPadrao))) : of<GrupoMenu[]>([])),
      map((telas) => this.montar(telas)),
    ),
    { initialValue: [] as GrupoRenderizado[] },
  );

  protected alternarMenu(): void {
    this.menuAberto.update((aberto) => !aberto);
  }

  protected logout(): void {
    this.auth.logout();
    void this.router.navigate(['/login']);
  }

  /** Abre o grupo da rota ativa; na Área de Trabalho deixa o primeiro grupo expandido. */
  protected grupoExpandido(grupo: GrupoRenderizado): boolean {
    const url = this.urlAtual() || '';
    if (grupo.itens.some((i) => url === i.rota || url.startsWith(i.rota + '/'))) return true;
    const lista = this.grupos();
    return (url === '/' || url.startsWith('/dashboard')) && lista[0]?.titulo === grupo.titulo;
  }

  private montar(grupos: GrupoMenu[]): GrupoRenderizado[] {
    return grupos
      .map((g) => {
        const comRotina: ItemMenu[] = g.rotinas
          .filter((r) => TELAS_POR_ROTINA[r.idRotina] && this.auth.podeAcessar(r.idRotina))
          .map((r) => ({
            rota: TELAS_POR_ROTINA[r.idRotina].rota,
            icone: TELAS_POR_ROTINA[r.idRotina].icone,
            rotulo: r.descricao,
            ordem: r.ordem,
          }));
        const semRotina: ItemMenu[] = ITENS_SEM_ROTINA
          .filter((i) => i.tela === g.chave
            && (!i.apenasAdmin || this.auth.acessoTotal())
            && (i.idRotina == null || this.auth.podeAcessar(i.idRotina)));

        const itens = [...comRotina, ...semRotina].sort((a, b) => a.ordem - b.ordem);
        return { titulo: g.descricao, itens };
      })
      .filter((g) => g.itens.length > 0);
  }
}
