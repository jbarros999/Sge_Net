import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CurrencyPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar } from '@angular/material/snack-bar';
import { BalanceteLinha, ContabilService } from '../../core/contabil.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';

/** Balancete de verificação: todas as contas com Σdébitos, Σcréditos e saldo no período. */
@Component({
  selector: 'app-balancete',
  imports: [
    FormsModule, CurrencyPipe, SgePageHeaderComponent,
    MatButtonModule, MatIconModule, MatFormFieldModule, MatInputModule,
  ],
  template: `
    <sge-page-header titulo="Balancete" icone="balance" />
    <div class="bl">
      <section class="filtro">
        <mat-form-field appearance="outline"><mat-label>De</mat-label>
          <input matInput type="date" [(ngModel)]="ini" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Até</mat-label>
          <input matInput type="date" [(ngModel)]="fim" /></mat-form-field>
        <button mat-flat-button class="sge-btn-brand" [disabled]="!ini() || !fim()" (click)="gerar()">
          <mat-icon>balance</mat-icon> Gerar
        </button>
      </section>

      @if (linhas(); as ls) {
        <table class="grade">
          <thead><tr><th>Código</th><th>Conta</th><th class="n">Saldo anterior</th><th class="n">Débitos</th><th class="n">Créditos</th><th class="n">Saldo</th></tr></thead>
          <tbody>
            @for (l of ls; track l.idConta) {
              <tr [class.sint]="l.idNatureza === 1">
                <td>{{ l.codigo }}</td><td>{{ l.descricao }}</td>
                <td class="n">{{ l.saldoAnterior | currency:'BRL':'symbol':'1.2-2' }}</td>
                <td class="n">{{ l.debito | currency:'BRL':'symbol':'1.2-2' }}</td>
                <td class="n">{{ l.credito | currency:'BRL':'symbol':'1.2-2' }}</td>
                <td class="n forte">{{ l.saldo | currency:'BRL':'symbol':'1.2-2' }}</td>
              </tr>
            } @empty { <tr><td colspan="6" class="vazio">Sem contas.</td></tr> }
          </tbody>
          <tfoot>
            <tr><td colspan="3">Totais</td>
              <td class="n forte">{{ totDeb() | currency:'BRL':'symbol':'1.2-2' }}</td>
              <td class="n forte">{{ totCred() | currency:'BRL':'symbol':'1.2-2' }}</td><td></td></tr>
          </tfoot>
        </table>
      } @else { <p class="dica">Escolha o período e clique em “Gerar”.</p> }
    </div>
  `,
  styles: [`
    .bl { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .filtro { display: flex; gap: 1rem; align-items: center; flex-wrap: wrap; }
    .grade { width: 100%; border-collapse: collapse; font-size: .85rem; }
    .grade th, .grade td { text-align: left; padding: .25rem .6rem; border-bottom: 1px solid var(--sge-border-subtle); }
    .grade th { font-size: .8rem; color: var(--sge-text-secondary); font-weight: 600; background: var(--sge-table-head); }
    .grade th.n, .grade td.n { text-align: right; }
    .grade tr.sint { background: var(--sge-brand-soft); font-weight: 600; }
    .grade td.forte { font-weight: 600; color: var(--sge-brand); }
    .grade tfoot td { font-weight: 700; border-top: 2px solid var(--sge-border); }
    .vazio, .dica { color: var(--sge-text-muted); font-style: italic; }
  `],
})
export class BalanceteComponent {
  private readonly contabil = inject(ContabilService);
  private readonly snack = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);

  readonly ini = signal(this.primeiroDiaMes());
  readonly fim = signal(this.hoje());
  readonly linhas = signal<BalanceteLinha[] | null>(null);
  readonly totDeb = computed(() => (this.linhas() ?? []).reduce((s, l) => s + l.debito, 0));
  readonly totCred = computed(() => (this.linhas() ?? []).reduce((s, l) => s + l.credito, 0));

  gerar(): void {
    const i = Math.floor(new Date(this.ini() + 'T00:00:00').getTime() / 1000);
    const f = Math.floor(new Date(this.fim() + 'T23:59:59').getTime() / 1000);
    this.contabil.balancete(i, f).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (l) => this.linhas.set(l),
      error: (e) => { const er = e?.error?.erros as string[] | undefined; this.snack.open(er?.length ? er.join(' ') : 'Falha ao gerar o balancete.', 'OK', { duration: 5000 }); },
    });
  }

  private hoje(): string { return this.iso(new Date()); }
  private primeiroDiaMes(): string { const d = new Date(); d.setDate(1); return this.iso(d); }
  private iso(d: Date): string { return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`; }
}
