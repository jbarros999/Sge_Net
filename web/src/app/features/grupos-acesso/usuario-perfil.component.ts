import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { SgeSelectBuscaComponent } from '../../shared/sge-select-busca/sge-select-busca.component';
import { UsuarioListItem } from '../../core/models/usuario';
import { UsuariosService } from '../../core/usuarios.service';
import { GrupoAcessoListItem, GruposAcessoService } from '../../core/grupos-acesso.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';

/**
 * Associação Usuário ↔ Perfis (admin): escolhe o usuário e marca os grupos de acesso dele.
 * As permissões efetivas são a união dos grupos marcados. Admin (acesso total) ignora os grupos.
 */
@Component({
  selector: 'app-usuario-perfil',
  imports: [
    FormsModule, SgePageHeaderComponent,
    MatFormFieldModule, SgeSelectBuscaComponent, MatCheckboxModule, MatButtonModule, MatIconModule, MatProgressBarModule,
  ],
  template: `
    <sge-page-header titulo="Usuários × Perfis" icone="manage_accounts" />

    <div class="up">
      <sge-select-busca class="up__user"
                        rotulo="Usuário"
                        subscriptSizing="dynamic"
                        [opcoes]="usuariosOpcoes()"
                        [(ngModel)]="usuarioId"
                        (ngModelChange)="carregarUsuario($event)" />

      @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }

      @if (avisoAdmin()) {
        <div class="up__aviso"><mat-icon>info</mat-icon>
          Este usuário é <strong>admin (acesso total)</strong> — vê tudo independentemente dos perfis abaixo.</div>
      }

      @if (usuarioId()) {
        @for (area of areas(); track area) {
          <section class="up__area">
            <h3>{{ area }}</h3>
            <div class="up__grid">
              @for (g of porArea()[area]; track g.id) {
                <mat-checkbox [checked]="marcados().has(g.id)" (change)="alternar(g.id, $event.checked)" [disabled]="!g.ativo">
                  <b>{{ g.nome }}</b> <span class="d">{{ g.descricao }}</span>
                </mat-checkbox>
              }
            </div>
          </section>
        }

        <div class="up__acoes">
          <button mat-flat-button class="sge-btn-brand" [disabled]="salvando()" (click)="salvar()">
            <mat-icon>save</mat-icon> Salvar perfis do usuário
          </button>
        </div>
      }
    </div>
  `,
  styles: [`
    .up { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .up__user { width: min(360px, 100%); }
    .up__aviso { display: flex; align-items: center; gap: .5rem; background: var(--sge-brand-soft); color: var(--sge-brand); border-radius: 8px; padding: .6rem 1rem; }
    .up__area h3 { margin: 0 0 .4rem; color: var(--sge-brand); font-size: .95rem; }
    .up__grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(280px, 1fr)); gap: .4rem 1rem; }
    .up__grid .d { color: #777; font-size: .82rem; }
    .up__acoes { margin-top: .5rem; }
  `],
})
export class UsuarioPerfilComponent {
  private readonly usuariosSvc = inject(UsuariosService);
  private readonly gruposSvc = inject(GruposAcessoService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snack = inject(MatSnackBar);

  readonly usuarios = signal<UsuarioListItem[]>([]);
  readonly usuariosOpcoes = computed(() =>
    this.usuarios().map((u) => ({ id: u.id, descricao: `${u.login}${u.acessoTotal ? ' (admin)' : ''}` })));
  readonly grupos = signal<GrupoAcessoListItem[]>([]);
  readonly usuarioId = signal<number | null>(null);
  readonly marcados = signal<Set<number>>(new Set());
  readonly carregando = signal(false);
  readonly salvando = signal(false);
  readonly avisoAdmin = signal(false);

  readonly porArea = computed(() => {
    const m: Record<string, GrupoAcessoListItem[]> = {};
    for (const g of this.grupos()) (m[g.area || 'Sem área'] ??= []).push(g);
    return m;
  });
  readonly areas = computed(() => Object.keys(this.porArea()).sort());

  constructor() {
    this.usuariosSvc
      .listar({ termo: '', ordenarPor: 'login', descendente: false, pagina: 1, tamanho: 500 })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((res) => this.usuarios.set(res.itens));
    this.gruposSvc.listar().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((gs) => this.grupos.set(gs));
  }

  carregarUsuario(idUsuario: number): void {
    if (!idUsuario) {
      this.usuarioId.set(null);
      this.marcados.set(new Set());
      this.avisoAdmin.set(false);
      return;
    }
    this.avisoAdmin.set(this.usuarios().find((u) => u.id === idUsuario)?.acessoTotal ?? false);
    this.carregando.set(true);
    this.gruposSvc.gruposDoUsuario(idUsuario).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (ids) => { this.marcados.set(new Set(ids)); this.carregando.set(false); },
      error: () => { this.carregando.set(false); this.snack.open('Falha ao carregar perfis.', 'OK', { duration: 4000 }); },
    });
  }

  alternar(id: number, marcado: boolean): void {
    this.marcados.update((s) => {
      const n = new Set(s);
      if (marcado) n.add(id); else n.delete(id);
      return n;
    });
  }

  salvar(): void {
    const id = this.usuarioId();
    if (id === null) return;
    this.salvando.set(true);
    this.gruposSvc.salvarGruposDoUsuario(id, [...this.marcados()]).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.salvando.set(false); this.snack.open('Perfis salvos. Efeito no próximo login do usuário.', 'OK', { duration: 4000 }); },
      error: () => { this.salvando.set(false); this.snack.open('Falha ao salvar perfis.', 'OK', { duration: 4000 }); },
    });
  }
}
