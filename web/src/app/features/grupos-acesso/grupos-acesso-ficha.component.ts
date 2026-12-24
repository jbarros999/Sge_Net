import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { map } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { GrupoAcessoGrade, GruposAcessoService, RotinaFlag, TelaGrade } from '../../core/grupos-acesso.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';
import { SgeEnterNextDirective } from '../../shared/sge-ficha/sge-enter-next.directive';

type Preset = 'nenhum' | 'leitura' | 'semexcl' | 'total' | 'custom';
interface RotinaUI extends RotinaFlag { preset: Preset; }
interface TelaUI extends Omit<TelaGrade, 'rotinas'> { rotinas: RotinaUI[]; }

/**
 * Ficha de um grupo de acesso (perfil). Cabeçalho (Área/Nome/Descrição) + grade de telas com PRESETS
 * por tela (Total / Só leitura / Sem exclusão / Personalizado) e aplicação em massa — evita micro-gestão
 * tela-a-tela. "Sem exclusão" = emite/altera mas não cancela (o caso Operador). Grava as 6 flags.
 */
@Component({
  selector: 'app-grupos-acesso-ficha',
  imports: [
    FormsModule, SgePageHeaderComponent,
    MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonToggleModule,
    MatCheckboxModule, MatButtonModule, MatIconModule, MatProgressBarModule, SgeEnterNextDirective,
  ],
  template: `
    <sge-page-header [titulo]="id() ? 'Editar grupo de acesso' : 'Novo grupo de acesso'" icone="groups" />

    @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }

    <div class="gf" sgeEnterNext>
      <section class="gf__cab">
        <mat-form-field appearance="outline"><mat-label>Área</mat-label>
          <input matInput [(ngModel)]="area" placeholder="Ex.: Financeiro, Faturamento" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Nome do perfil</mat-label>
          <input matInput [(ngModel)]="nome" placeholder="Ex.: Gestor, Operador" /></mat-form-field>
        <mat-form-field appearance="outline" class="gf__desc"><mat-label>Descrição</mat-label>
          <input matInput [(ngModel)]="descricao" /></mat-form-field>
      </section>

      <div class="gf__massa">
        <span>Aplicar a todas as telas:</span>
        <button mat-stroked-button (click)="aplicarTodas('total')"><mat-icon>done_all</mat-icon> Total</button>
        <button mat-stroked-button (click)="aplicarTodas('leitura')"><mat-icon>visibility</mat-icon> Só leitura</button>
        <button mat-stroked-button (click)="aplicarTodas('semexcl')"><mat-icon>block</mat-icon> Sem exclusão</button>
        <button mat-stroked-button (click)="aplicarTodas('nenhum')"><mat-icon>clear</mat-icon> Limpar</button>
      </div>

      @for (t of telas(); track t.chave) {
        <section class="gf__tela">
          <h3>{{ t.descricao }}</h3>
          <table class="gf__tab">
            <thead><tr><th class="rot">Tela</th><th class="pre">Permissão</th><th class="cks">Detalhe</th></tr></thead>
            <tbody>
              @for (r of t.rotinas; track r.idRotina) {
                <tr>
                  <td class="rot">{{ r.descricao }}</td>
                  <td class="pre">
                    <mat-button-toggle-group [(ngModel)]="r.preset" (ngModelChange)="aplicar(r, $event)" hideSingleSelectionIndicator>
                      <mat-button-toggle value="nenhum" matTooltip="Sem acesso">—</mat-button-toggle>
                      <mat-button-toggle value="leitura" matTooltip="Abrir/consultar/imprimir">Leitura</mat-button-toggle>
                      <mat-button-toggle value="semexcl" matTooltip="Inclui/altera, não exclui/cancela">Sem exclusão</mat-button-toggle>
                      <mat-button-toggle value="total" matTooltip="Acesso total">Total</mat-button-toggle>
                      <mat-button-toggle value="custom" matTooltip="Personalizado">Custom</mat-button-toggle>
                    </mat-button-toggle-group>
                  </td>
                  <td class="cks">
                    @if (r.preset === 'custom') {
                      <mat-checkbox [(ngModel)]="r.acessar" (ngModelChange)="recalc(r)">Acessar</mat-checkbox>
                      <mat-checkbox [(ngModel)]="r.incluir" (ngModelChange)="recalc(r)">Incluir</mat-checkbox>
                      <mat-checkbox [(ngModel)]="r.alterar" (ngModelChange)="recalc(r)">Alterar</mat-checkbox>
                      <mat-checkbox [(ngModel)]="r.excluir" (ngModelChange)="recalc(r)">Excluir</mat-checkbox>
                      <mat-checkbox [(ngModel)]="r.consultar" (ngModelChange)="recalc(r)">Consultar</mat-checkbox>
                      <mat-checkbox [(ngModel)]="r.imprimir" (ngModelChange)="recalc(r)">Imprimir</mat-checkbox>
                    } @else {
                      <span class="resumo">{{ resumo(r) }}</span>
                    }
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </section>
      }

      <div class="gf__acoes">
        <button mat-button (click)="voltar()">Cancelar</button>
        <button mat-flat-button class="sge-btn-brand" [disabled]="salvando() || !nome().trim()" (click)="salvar()">
          <mat-icon>save</mat-icon> Salvar grupo
        </button>
      </div>
    </div>
  `,
  styles: [`
    .gf { display: flex; flex-direction: column; gap: 1rem; padding-top: 1rem; }
    .gf__cab { display: flex; gap: 1rem; flex-wrap: wrap; }
    .gf__cab mat-form-field { width: 240px; }
    .gf__cab .gf__desc { flex: 1; min-width: 280px; }
    .gf__massa { display: flex; align-items: center; gap: .5rem; flex-wrap: wrap; background: var(--sge-table-head); padding: .5rem .8rem; border-radius: 8px; }
    .gf__massa span { font-weight: 600; color: #455; margin-right: .3rem; }
    .gf__tela h3 { margin: 0 0 .3rem; color: var(--sge-brand); font-size: .95rem; }
    .gf__tab { width: 100%; border-collapse: collapse; font-size: .88rem; background: #fff; }
    .gf__tab th { text-align: left; background: var(--sge-table-head); font-weight: 600; padding: 2px 12px; height: 32px; }
    .gf__tab td { padding: 4px 12px; border-bottom: 1px solid var(--sge-border-subtle); vertical-align: middle; }
    .gf__tab td.rot { min-width: 200px; }
    .gf__tab td.cks { display: flex; gap: .8rem; flex-wrap: wrap; align-items: center; }
    .gf__tab .resumo { color: #777; font-size: .82rem; }
    .gf__acoes { display: flex; justify-content: flex-end; gap: .6rem; margin-top: .5rem; }
    mat-button-toggle-group { font-size: .8rem; }
  `],
})
export class GruposAcessoFichaComponent {
  private readonly service = inject(GruposAcessoService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snack = inject(MatSnackBar);

  readonly id = signal(0);
  readonly area = signal('');
  readonly nome = signal('');
  readonly descricao = signal('');
  readonly idStatus = signal(1);
  readonly telas = signal<TelaUI[]>([]);
  readonly carregando = signal(false);
  readonly salvando = signal(false);

  constructor() {
    const p = this.route.snapshot.paramMap.get('id');
    const idGrupo = p && p !== 'novo' ? Number(p) : 0;
    this.id.set(idGrupo);
    this.carregar(idGrupo);
  }

  private carregar(idGrupo: number): void {
    this.carregando.set(true);
    this.service.grade(idGrupo).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (g: GrupoAcessoGrade) => {
        this.area.set(g.area); this.nome.set(g.nome); this.descricao.set(g.descricao); this.idStatus.set(g.idStatus || 1);
        this.telas.set(g.telas.map((t) => ({
          ...t, rotinas: t.rotinas.map((r) => ({ ...r, preset: this.presetDe(r) })),
        })));
        this.carregando.set(false);
      },
      error: () => { this.carregando.set(false); this.snack.open('Falha ao carregar o grupo.', 'OK', { duration: 4000 }); },
    });
  }

  private presetDe(r: RotinaFlag): Preset {
    const { acessar, incluir, alterar, excluir, consultar, imprimir } = r;
    if (!acessar && !incluir && !alterar && !excluir && !consultar && !imprimir) return 'nenhum';
    if (acessar && incluir && alterar && excluir && consultar && imprimir) return 'total';
    if (acessar && consultar && imprimir && !incluir && !alterar && !excluir) return 'leitura';
    if (acessar && incluir && alterar && consultar && imprimir && !excluir) return 'semexcl';
    return 'custom';
  }

  aplicar(r: RotinaUI, preset: Preset): void {
    const set = (a: boolean, i: boolean, al: boolean, e: boolean, c: boolean, im: boolean) => {
      r.acessar = a; r.incluir = i; r.alterar = al; r.excluir = e; r.consultar = c; r.imprimir = im;
    };
    switch (preset) {
      case 'nenhum': set(false, false, false, false, false, false); break;
      case 'leitura': set(true, false, false, false, true, true); break;
      case 'semexcl': set(true, true, true, false, true, true); break;
      case 'total': set(true, true, true, true, true, true); break;
      case 'custom': break; // mantém o que está; usuário ajusta nos checkboxes
    }
    r.preset = preset;
  }

  recalc(r: RotinaUI): void { r.preset = this.presetDe(r); }

  aplicarTodas(preset: Preset): void {
    this.telas.update((ts) => {
      for (const t of ts) for (const r of t.rotinas) this.aplicar(r, preset);
      return [...ts];
    });
  }

  resumo(r: RotinaFlag): string {
    const fls = [
      r.acessar && 'Acessar', r.incluir && 'Incluir', r.alterar && 'Alterar',
      r.excluir && 'Excluir', r.consultar && 'Consultar', r.imprimir && 'Imprimir',
    ].filter(Boolean);
    return fls.length ? fls.join(' · ') : 'sem acesso';
  }

  salvar(): void {
    const input = {
      area: this.area().trim(), nome: this.nome().trim(), descricao: this.descricao().trim(), idStatus: this.idStatus(),
      rotinas: this.telas().flatMap((t) => t.rotinas).map((r) => ({
        idRotina: r.idRotina, acessar: r.acessar, incluir: r.incluir, alterar: r.alterar,
        excluir: r.excluir, consultar: r.consultar, imprimir: r.imprimir,
      })),
    };
    this.salvando.set(true);
    const ok = () => {
      this.salvando.set(false);
      this.snack.open('Grupo salvo. Usuários veem a mudança no próximo login.', 'OK', { duration: 4000 });
      this.voltar();
    };
    const falha = () => { this.salvando.set(false); this.snack.open('Falha ao salvar o grupo.', 'OK', { duration: 4000 }); };
    const obs$ = this.id()
      ? this.service.atualizar(this.id(), input)
      : this.service.criar(input).pipe(map(() => undefined));
    obs$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: ok, error: falha });
  }

  voltar(): void { void this.router.navigate(['/grupos-acesso']); }
}
