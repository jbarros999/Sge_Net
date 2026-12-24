import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CurrencyPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { ApuracaoFiscalResultado, FiscalService } from '../../core/fiscal.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';

/**
 * Apuração Fiscal ICMS/IPI — lê o livro fiscal (arq_livrofiscal, alimentado no Confirmar da nota) e
 * apura, por período, o débito das saídas vs o crédito das entradas (fórmulas do legado clsRegApuracao2),
 * com o detalhe por faixa de CFOP (clsPRegApuracaoIcms/IPI).
 */
@Component({
  selector: 'app-apuracao-fiscal',
  imports: [
    FormsModule, CurrencyPipe, SgePageHeaderComponent,
    MatButtonModule, MatIconModule, MatProgressBarModule, MatFormFieldModule, MatInputModule,
  ],
  template: `
    <sge-page-header titulo="Apuração Fiscal (ICMS / IPI)" icone="receipt_long" />

    <div class="ap">
      <section class="filtro no-print">
        <mat-form-field appearance="outline"><mat-label>Data inicial</mat-label>
          <input matInput type="date" [(ngModel)]="dataInicio" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Data final</mat-label>
          <input matInput type="date" [(ngModel)]="dataFim" /></mat-form-field>
        <button mat-flat-button class="sge-btn-brand" [disabled]="carregando() || !dataInicio() || !dataFim()" (click)="apurar()">
          <mat-icon>calculate</mat-icon> Apurar
        </button>
        @if (resultado()) {
          <button mat-stroked-button (click)="imprimir()"><mat-icon>print</mat-icon> Imprimir</button>
        }
      </section>

      @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }

      @if (resultado(); as r) {
        <p class="periodo">Período: {{ r.dataInicio }} a {{ r.dataFim }}</p>
        @for (bloco of [{ t: 'ICMS', a: r.icms }, { t: 'IPI', a: r.ipi }]; track bloco.t) {
          <section class="bloco">
            <h3>{{ bloco.t }}</h3>
            <div class="grid">
              <div class="resumo">
                <div class="lin"><span>Débito (saídas)</span><b>{{ bloco.a.totalSaidas | currency:'BRL':'symbol':'1.2-2' }}</b></div>
                @if (bloco.a.outrosDebitos || bloco.a.estornoCreditos) {
                  <div class="lin sub"><span>+ Outros débitos / estorno de crédito</span><b>{{ bloco.a.outrosDebitos + bloco.a.estornoCreditos | currency:'BRL':'symbol':'1.2-2' }}</b></div>
                }
                <div class="lin tot"><span>Subtotal débito</span><b>{{ bloco.a.subTotalDebito | currency:'BRL':'symbol':'1.2-2' }}</b></div>
                <div class="lin"><span>Crédito (entradas)</span><b>{{ bloco.a.totalEntradas | currency:'BRL':'symbol':'1.2-2' }}</b></div>
                @if (bloco.a.outrosCreditos || bloco.a.estornoDebitos) {
                  <div class="lin sub"><span>+ Outros créditos / estorno de débito</span><b>{{ bloco.a.outrosCreditos + bloco.a.estornoDebitos | currency:'BRL':'symbol':'1.2-2' }}</b></div>
                }
                <div class="lin tot"><span>Subtotal crédito</span><b>{{ bloco.a.subTotalCredito | currency:'BRL':'symbol':'1.2-2' }}</b></div>
                @if (bloco.a.ehSaldoCredor) {
                  <div class="lin final credor"><span>Saldo credor a transportar</span><b>{{ bloco.a.saldoCredorApurado | currency:'BRL':'symbol':'1.2-2' }}</b></div>
                } @else {
                  <div class="lin final devedor"><span>Imposto a recolher</span><b>{{ bloco.a.impostoRecolher | currency:'BRL':'symbol':'1.2-2' }}</b></div>
                }
              </div>

              <table class="grade">
                <thead>
                  <tr><th>CFOP</th><th>Grupo</th><th class="n">Vl. contábil</th><th class="n">Base</th><th class="n">{{ bloco.t }}</th><th class="n">Isentas</th><th class="n">Outras</th></tr>
                </thead>
                <tbody>
                  @for (l of bloco.a.linhas; track l.cfop) {
                    <tr>
                      <td>{{ l.cfop }}</td>
                      <td>{{ l.grupo }}</td>
                      <td class="n">{{ l.valorContabil | currency:'BRL':'symbol':'1.2-2' }}</td>
                      <td class="n">{{ l.baseCalc | currency:'BRL':'symbol':'1.2-2' }}</td>
                      <td class="n forte">{{ l.valor | currency:'BRL':'symbol':'1.2-2' }}</td>
                      <td class="n">{{ l.isentas | currency:'BRL':'symbol':'1.2-2' }}</td>
                      <td class="n">{{ l.outras | currency:'BRL':'symbol':'1.2-2' }}</td>
                    </tr>
                  } @empty {
                    <tr><td colspan="7" class="vazio">Sem movimento de {{ bloco.t }} no período.</td></tr>
                  }
                </tbody>
              </table>
            </div>
          </section>
        }
      } @else {
        <p class="dica">Escolha o período e clique em “Apurar”.</p>
      }
    </div>
  `,
  styles: [`
    .ap { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .filtro { display: flex; gap: 1rem; align-items: center; flex-wrap: wrap; }
    .periodo { font-size: .85rem; color: var(--sge-text-secondary); margin: 0; }
    .bloco { border: 1px solid #e6e8f0; border-radius: 8px; padding: .75rem 1rem 1rem; }
    .bloco h3 { margin: 0 0 .6rem; color: var(--sge-brand); font-size: 1rem; }
    .grid { display: grid; grid-template-columns: 320px 1fr; gap: 1.25rem; align-items: start; }
    .resumo { display: flex; flex-direction: column; gap: .15rem; font-size: .85rem; }
    .resumo .lin { display: flex; justify-content: space-between; gap: 1rem; padding: .2rem 0; border-bottom: 1px dashed #eee; }
    .resumo .lin.sub { color: var(--sge-text-secondary); font-size: .8rem; }
    .resumo .lin.tot b { color: rgba(0,0,0,.85); }
    .resumo .lin.final { margin-top: .35rem; border: 0; border-radius: 6px; padding: .4rem .6rem; font-size: .95rem; }
    .resumo .lin.final.devedor { background: #fdecea; color: #b71c1c; }
    .resumo .lin.final.credor { background: #e8f5e9; color: #1b5e20; }
    .grade { width: 100%; border-collapse: collapse; font-size: .82rem; }
    .grade th, .grade td { text-align: left; padding: .25rem .55rem; border-bottom: 1px solid var(--sge-border-subtle); }
    .grade th { font-size: .78rem; color: var(--sge-text-secondary); font-weight: 600; background: var(--sge-table-head); }
    .grade th.n, .grade td.n { text-align: right; }
    .grade tbody tr:nth-child(even) { background: var(--sge-zebra); }
    .grade td.forte { font-weight: 600; color: var(--sge-brand); }
    .vazio, .dica { color: var(--sge-text-muted); font-style: italic; }
    @media (max-width: 900px) { .grid { grid-template-columns: 1fr; } }
    @media print { .no-print { display: none; } }
  `],
})
export class ApuracaoFiscalComponent {
  private readonly fiscal = inject(FiscalService);
  private readonly destroyRef = inject(DestroyRef);

  readonly dataInicio = signal('');
  readonly dataFim = signal('');
  readonly carregando = signal(false);
  readonly resultado = signal<ApuracaoFiscalResultado | null>(null);

  apurar(): void {
    if (!this.dataInicio() || !this.dataFim()) return;
    this.carregando.set(true);
    this.fiscal.apurar(this.dataInicio(), this.dataFim())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (r) => { this.resultado.set(r); this.carregando.set(false); },
        error: () => { this.resultado.set(null); this.carregando.set(false); },
      });
  }

  imprimir(): void {
    window.print();
  }
}
