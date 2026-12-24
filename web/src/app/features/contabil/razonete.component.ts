import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { SgeSelectBuscaComponent } from '../../shared/sge-select-busca/sge-select-busca.component';
import { Razonete, ContabilService } from '../../core/contabil.service';
import { LookupsService } from '../../core/lookups.service';
import { ItemLookup } from '../../core/models/item-lookup';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';
import { SgeEnterNextDirective } from '../../shared/sge-ficha/sge-enter-next.directive';

/**
 * Razonete (razão) de uma conta contábil — fiel ao clsExtratoConta: dado uma conta + período,
 * lista os lançamentos (arq_lancto) com débito/crédito e saldo corrente. Saldo = SaldoInicial da
 * conta + Σdébitos − Σcréditos. Read-only.
 */
@Component({
  selector: 'app-razonete',
  imports: [
    FormsModule, CurrencyPipe, DatePipe, SgePageHeaderComponent,
    MatButtonModule, MatIconModule, MatProgressBarModule, MatFormFieldModule, MatInputModule, SgeSelectBuscaComponent, SgeEnterNextDirective,
  ],
  template: `
    <sge-page-header titulo="Razonete (Contábil)" icone="account_balance" />

    <div class="rz" sgeEnterNext>
      <section class="filtro">
        <sge-select-busca class="conta" rotulo="Conta contábil" [opcoes]="contas()" [(ngModel)]="idConta" />
        <mat-form-field appearance="outline"><mat-label>Data inicial</mat-label>
          <input matInput type="date" [(ngModel)]="dataInicio" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Data final</mat-label>
          <input matInput type="date" [(ngModel)]="dataFim" /></mat-form-field>
        <button mat-flat-button class="sge-btn-brand" [disabled]="carregando() || !idConta() || !dataInicio() || !dataFim()" (click)="gerar()">
          <mat-icon>account_balance</mat-icon> Gerar
        </button>
      </section>

      @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }

      @if (resultado(); as r) {
        <h3 class="tit">{{ r.contaCodigo }} — {{ r.contaDescricao }}</h3>
        <table class="grade">
          <thead>
            <tr><th>Data</th><th>Histórico</th><th>Documento</th><th class="n">Débito</th><th class="n">Crédito</th><th class="n">Saldo</th></tr>
          </thead>
          <tbody>
            <tr class="ant"><td colspan="5">Saldo anterior</td><td class="n forte">{{ r.saldoAnterior | currency:'BRL':'symbol':'1.2-2' }}</td></tr>
            @for (l of r.linhas; track $index) {
              <tr>
                <td>{{ l.data * 1000 | date:'dd/MM/yyyy' }}</td>
                <td>{{ l.historico }}</td>
                <td>{{ l.documento }}</td>
                <td class="n">{{ l.debito ? (l.debito | currency:'BRL':'symbol':'1.2-2') : '' }}</td>
                <td class="n">{{ l.credito ? (l.credito | currency:'BRL':'symbol':'1.2-2') : '' }}</td>
                <td class="n">{{ l.saldo | currency:'BRL':'symbol':'1.2-2' }}</td>
              </tr>
            } @empty {
              <tr><td colspan="6" class="vazio">Nenhum lançamento no período.</td></tr>
            }
          </tbody>
          <tfoot>
            <tr>
              <td colspan="3">Totais do período</td>
              <td class="n forte">{{ r.totalDebito | currency:'BRL':'symbol':'1.2-2' }}</td>
              <td class="n forte">{{ r.totalCredito | currency:'BRL':'symbol':'1.2-2' }}</td>
              <td class="n forte">{{ r.saldoFinal | currency:'BRL':'symbol':'1.2-2' }}</td>
            </tr>
          </tfoot>
        </table>
      } @else {
        <p class="dica">Escolha a conta e o período e clique em “Gerar”.</p>
      }
    </div>
  `,
  styles: [`
    .rz { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .filtro { display: flex; gap: 1rem; align-items: center; flex-wrap: wrap; }
    .filtro .conta { min-width: 280px; }
    .tit { margin: .4rem 0 0; font-size: 1rem; }
    .grade { width: 100%; border-collapse: collapse; font-size: .85rem; }
    .grade th, .grade td { text-align: left; padding: .25rem .6rem; border-bottom: 1px solid var(--sge-border-subtle); }
    .grade th { font-size: .8rem; color: var(--sge-text-secondary); font-weight: 600; background: var(--sge-table-head); }
    .grade th.n, .grade td.n { text-align: right; }
    .grade tbody tr:nth-child(even) { background: var(--sge-zebra); }
    .grade tr.ant td { color: var(--sge-text-secondary); font-style: italic; background: #fbfbfe; }
    .grade td.forte { font-weight: 600; color: var(--sge-brand); }
    .grade tfoot td { font-weight: 700; border-top: 2px solid var(--sge-border); }
    .vazio, .dica { color: var(--sge-text-muted); font-style: italic; }
  `],
})
export class RazoneteComponent {
  private readonly contabil = inject(ContabilService);
  private readonly lookups = inject(LookupsService);
  private readonly snack = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);

  readonly contas = signal<ItemLookup[]>([]);
  readonly idConta = signal(0);
  readonly dataInicio = signal('');
  readonly dataFim = signal('');
  readonly carregando = signal(false);
  readonly resultado = signal<Razonete | null>(null);

  constructor() {
    this.lookups.contasContabeis().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((c) => this.contas.set(c));
  }

  gerar(): void {
    if (!this.idConta() || !this.dataInicio() || !this.dataFim()) return;
    const ini = Math.floor(new Date(this.dataInicio() + 'T00:00:00').getTime() / 1000);
    const fim = Math.floor(new Date(this.dataFim() + 'T23:59:59').getTime() / 1000);
    this.carregando.set(true);
    this.contabil.razonete(this.idConta(), ini, fim)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (r) => { this.resultado.set(r); this.carregando.set(false); },
        error: (e) => {
          this.carregando.set(false);
          const erros = e?.error?.erros as string[] | undefined;
          this.snack.open(erros?.length ? erros.join(' ') : 'Falha ao gerar o razonete.', 'OK', { duration: 5000 });
        },
      });
  }
}
