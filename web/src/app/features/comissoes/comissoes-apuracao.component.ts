import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { ApuracaoComissao, ComissoesService } from '../../core/comissoes.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';

/**
 * Apuração de Comissões (NOVO — não existe no legado): por período, soma as vendas (pedidos de saída
 * Confirmado/Faturado) de cada vendedor e aplica o % efetivo (cad_vendedores.COMISSAO, fallback na
 * tabela cad_comissoes via IDCOMISSAO). Rotina 59.
 */
@Component({
  selector: 'app-comissoes-apuracao',
  imports: [
    FormsModule, CurrencyPipe, DecimalPipe, SgePageHeaderComponent,
    MatButtonModule, MatIconModule, MatProgressBarModule, MatFormFieldModule, MatInputModule,
  ],
  template: `
    <sge-page-header titulo="Apuração de Comissões" icone="percent" />

    <div class="ap">
      <section class="filtro">
        <mat-form-field appearance="outline"><mat-label>Data inicial</mat-label>
          <input matInput type="date" [(ngModel)]="dataInicio" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Data final</mat-label>
          <input matInput type="date" [(ngModel)]="dataFim" /></mat-form-field>
        <button mat-flat-button class="sge-btn-brand" [disabled]="carregando() || !dataInicio() || !dataFim()" (click)="apurar()">
          <mat-icon>calculate</mat-icon> Apurar
        </button>
      </section>

      @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }

      @if (resultado(); as r) {
        <table class="grade">
          <thead>
            <tr><th>Vendedor</th><th class="n">Pedidos</th><th class="n">Total vendas</th><th class="n">%</th><th class="n">Comissão</th></tr>
          </thead>
          <tbody>
            @for (l of r.linhas; track l.idVendedor) {
              <tr>
                <td>{{ l.vendedor }}</td>
                <td class="n">{{ l.qtdPedidos }}</td>
                <td class="n">{{ l.totalVendas | currency:'BRL':'symbol':'1.2-2' }}</td>
                <td class="n">{{ l.percentual | number:'1.2-2' }}</td>
                <td class="n forte">{{ l.comissao | currency:'BRL':'symbol':'1.2-2' }}</td>
              </tr>
            } @empty {
              <tr><td colspan="5" class="vazio">Nenhuma venda no período.</td></tr>
            }
          </tbody>
          @if (r.linhas.length) {
            <tfoot>
              <tr><td>Total</td><td></td><td class="n">{{ r.totalVendas | currency:'BRL':'symbol':'1.2-2' }}</td><td></td><td class="n forte">{{ r.totalComissao | currency:'BRL':'symbol':'1.2-2' }}</td></tr>
            </tfoot>
          }
        </table>
      } @else {
        <p class="dica">Escolha o período e clique em “Apurar”.</p>
      }
    </div>
  `,
  styles: [`
    .ap { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .filtro { display: flex; gap: 1rem; align-items: center; flex-wrap: wrap; }
    .grade { width: 100%; border-collapse: collapse; font-size: .85rem; }
    .grade th, .grade td { text-align: left; padding: .25rem .6rem; border-bottom: 1px solid var(--sge-border-subtle); }
    .grade th { font-size: .8rem; color: var(--sge-text-secondary); font-weight: 600; background: var(--sge-table-head); }
    .grade th.n, .grade td.n { text-align: right; }
    .grade tbody tr:nth-child(even) { background: var(--sge-zebra); }
    .grade td.forte { font-weight: 600; color: var(--sge-brand); }
    .grade tfoot td { font-weight: 700; border-top: 2px solid var(--sge-border); }
    .vazio, .dica { color: var(--sge-text-muted); font-style: italic; }
  `],
})
export class ComissoesApuracaoComponent {
  private readonly comissoes = inject(ComissoesService);
  private readonly destroyRef = inject(DestroyRef);

  readonly dataInicio = signal('');
  readonly dataFim = signal('');
  readonly carregando = signal(false);
  readonly resultado = signal<{ linhas: ApuracaoComissao[]; totalVendas: number; totalComissao: number } | null>(null);

  apurar(): void {
    if (!this.dataInicio() || !this.dataFim()) return;
    this.carregando.set(true);
    this.comissoes.apurar(this.dataInicio(), this.dataFim())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (r) => { this.resultado.set(r); this.carregando.set(false); },
        error: () => { this.resultado.set({ linhas: [], totalVendas: 0, totalComissao: 0 }); this.carregando.set(false); },
      });
  }
}
