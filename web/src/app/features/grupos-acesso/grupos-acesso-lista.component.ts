import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { GrupoAcessoListItem, GruposAcessoService } from '../../core/grupos-acesso.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';

/** Lista de grupos de acesso (perfis), agrupados por Área. Admin gerencia os perfis aqui. */
@Component({
  selector: 'app-grupos-acesso-lista',
  imports: [RouterLink, SgePageHeaderComponent, MatButtonModule, MatIconModule, MatProgressBarModule],
  template: `
    <sge-page-header titulo="Grupos de Acesso" icone="groups">
      <button mat-flat-button class="sge-btn-brand" routerLink="/grupos-acesso/novo">
        <mat-icon>add</mat-icon> Novo grupo
      </button>
    </sge-page-header>

    @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }

    <div class="ga">
      @for (area of areas(); track area) {
        <section class="ga__area">
          <h3>{{ area }}</h3>
          <table class="ga__tab">
            <thead><tr>
              <th>Perfil</th><th>Descrição</th>
              <th><button type="button" class="ordem-status" (click)="alternarOrdemStatus()">Status {{ statusAscendente() ? '↑' : '↓' }}</button></th>
              <th class="n">Telas</th><th class="n">Usuários</th><th></th>
            </tr></thead>
            <tbody>
              @for (g of porArea()[area]; track g.id) {
                <tr [class.inativo]="!g.ativo" (click)="editar(g.id)">
                  <td><b>{{ g.nome }}</b></td>
                  <td class="desc">{{ g.descricao }}</td>
                  <td>{{ g.ativo ? 'Ativo' : 'Inativo' }}</td>
                  <td class="n">{{ g.qtdRotinas }}</td>
                  <td class="n">{{ g.qtdUsuarios }}</td>
                  <td class="acoes">
                    <button mat-icon-button (click)="$event.stopPropagation(); editar(g.id)" matTooltip="Editar"><mat-icon>edit</mat-icon></button>
                    @if (g.ativo) {
                      <button mat-icon-button (click)="$event.stopPropagation(); inativar(g)" matTooltip="Inativar"><mat-icon>block</mat-icon></button>
                    }
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </section>
      } @empty {
        @if (!carregando()) { <p class="vazio">Nenhum grupo cadastrado. Crie o primeiro.</p> }
      }
    </div>
  `,
  styles: [`
    .ga { display: flex; flex-direction: column; gap: 1.2rem; padding: 1rem 0; }
    .ga__area h3 { margin: 0 0 .4rem; color: var(--sge-brand); font-size: 1rem; }
    .ga__tab { width: 100%; border-collapse: collapse; font-size: .9rem; background: #fff; }
    .ga__tab th { text-align: left; background: var(--sge-table-head); font-weight: 600; padding: 2px 12px; height: 34px; }
    .ga__tab th.n, .ga__tab td.n { text-align: right; width: 90px; }
    .ordem-status { border: 0; padding: 0; background: none; color: inherit; font: inherit; font-weight: inherit; cursor: pointer; }
    .ga__tab td { padding: 4px 12px; height: 36px; border-bottom: 1px solid var(--sge-border-subtle); cursor: pointer; }
    .ga__tab tbody tr:nth-child(even) { background: var(--sge-zebra); }
    .ga__tab tbody tr:hover { background: var(--sge-brand-soft); }
    .ga__tab tr.inativo td { color: #999; }
    .ga__tab td.desc { color: #666; }
    .ga__tab td.acoes { text-align: right; white-space: nowrap; cursor: default; }
    .vazio { color: #999; padding: 1rem; }
  `],
})
export class GruposAcessoListaComponent {
  private readonly service = inject(GruposAcessoService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly snack = inject(MatSnackBar);

  readonly grupos = signal<GrupoAcessoListItem[]>([]);
  readonly carregando = signal(false);
  readonly statusAscendente = signal(true);

  readonly porArea = computed(() => {
    const m: Record<string, GrupoAcessoListItem[]> = {};
    for (const g of this.grupos()) (m[g.area || 'Sem área'] ??= []).push(g);
    const direcao = this.statusAscendente() ? 1 : -1;
    for (const grupos of Object.values(m)) {
      grupos.sort((a, b) =>
        (a.ativo ? 'Ativo' : 'Inativo').localeCompare(b.ativo ? 'Ativo' : 'Inativo', 'pt-BR') * direcao
        || a.nome.localeCompare(b.nome, 'pt-BR'));
    }
    return m;
  });
  readonly areas = computed(() => Object.keys(this.porArea()).sort());

  constructor() { this.carregar(); }

  carregar(): void {
    this.carregando.set(true);
    this.service.listar().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (gs) => { this.grupos.set(gs); this.carregando.set(false); },
      error: () => { this.carregando.set(false); this.snack.open('Falha ao carregar grupos.', 'OK', { duration: 4000 }); },
    });
  }

  editar(id: number): void { void this.router.navigate(['/grupos-acesso', id]); }
  alternarOrdemStatus(): void { this.statusAscendente.update((ascendente) => !ascendente); }

  inativar(g: GrupoAcessoListItem): void {
    if (!confirm(`Inativar o grupo "${g.area} — ${g.nome}"? Usuários perdem o acesso concedido por ele.`)) return;
    this.service.inativar(g.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.snack.open('Grupo inativado.', 'OK', { duration: 3000 }); this.carregar(); },
      error: () => this.snack.open('Falha ao inativar.', 'OK', { duration: 4000 }),
    });
  }
}
