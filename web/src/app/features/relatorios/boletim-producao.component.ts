import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { BoletimProducao, RelatoriosService } from '../../core/relatorios.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';
import { ColRelatorio, exportarCsvRelatorio, imprimirRelatorio } from '../../shared/relatorio-print';

const fmtData = (u: number) => (u > 0 ? new Date(u * 1000).toLocaleDateString('pt-BR') : '');
const fmtNum = (n: number) => Number(n).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

@Component({
  selector: 'app-boletim-producao',
  imports: [
    FormsModule, DatePipe, DecimalPipe, SgePageHeaderComponent,
    MatButtonModule, MatIconModule, MatProgressBarModule, MatFormFieldModule, MatInputModule,
  ],
  template: `
    <sge-page-header titulo="Boletim de Produção" icone="precision_manufacturing" />
    <div class="rel">
      <section class="filtro">
        <mat-form-field appearance="outline"><mat-label>Data inicial</mat-label><input matInput type="date" [(ngModel)]="dataInicio" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Data final</mat-label><input matInput type="date" [(ngModel)]="dataFim" /></mat-form-field>
        <button mat-flat-button class="sge-btn-brand" [disabled]="carregando() || !dataInicio() || !dataFim()" (click)="gerar()"><mat-icon>search</mat-icon> Gerar</button>
        @if (linhas().length) {
          <button mat-stroked-button (click)="exportar()"><mat-icon>download</mat-icon> CSV</button>
          <button mat-stroked-button (click)="imprimir()"><mat-icon>print</mat-icon> Imprimir</button>
        }
      </section>
      @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }
      @if (gerado()) {
        <table class="grade">
          <thead><tr><th>OP</th><th>Produto</th><th class="n">A produzir</th><th class="n">Produzido</th><th class="n">Lotes</th><th>Data</th><th>Status</th></tr></thead>
          <tbody>
            @for (l of linhas(); track l.idProducao) {
              <tr><td>{{ l.idProducao }}</td><td>{{ l.produto }}</td><td class="n">{{ l.quantPedida | number:'1.2-2' }}</td>
              <td class="n">{{ l.quantBaixa | number:'1.2-2' }}</td><td class="n">{{ l.qtdLotes }}</td>
              <td>{{ (l.data * 1000) | date:'dd/MM/yyyy' }}</td><td>{{ l.status }}</td></tr>
            } @empty { <tr><td colspan="7" class="vazio">Nenhuma produção no período.</td></tr> }
          </tbody>
        </table>
      } @else { <p class="dica">Escolha o período e clique em “Gerar”.</p> }
    </div>
  `,
  styles: [`
    .rel { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .filtro { display: flex; gap: 1rem; align-items: center; flex-wrap: wrap; }
    .grade { width: 100%; border-collapse: collapse; font-size: .85rem; }
    .grade th, .grade td { text-align: left; padding: .25rem .6rem; border-bottom: 1px solid var(--sge-border-subtle); }
    .grade th { font-size: .8rem; color: var(--sge-text-secondary); font-weight: 600; background: var(--sge-table-head); }
    .grade th.n, .grade td.n { text-align: right; }
    .grade tbody tr:nth-child(even) { background: var(--sge-zebra); }
    .vazio, .dica { color: var(--sge-text-muted); font-style: italic; }
  `],
})
export class BoletimProducaoComponent {
  private readonly relatorios = inject(RelatoriosService);
  private readonly destroyRef = inject(DestroyRef);

  readonly dataInicio = signal('');
  readonly dataFim = signal('');
  readonly carregando = signal(false);
  readonly gerado = signal(false);
  readonly linhas = signal<BoletimProducao[]>([]);

  private readonly cols: ColRelatorio<BoletimProducao>[] = [
    { titulo: 'OP', valor: (l) => String(l.idProducao) },
    { titulo: 'Produto', valor: (l) => l.produto },
    { titulo: 'A produzir', valor: (l) => fmtNum(l.quantPedida), n: true },
    { titulo: 'Produzido', valor: (l) => fmtNum(l.quantBaixa), n: true },
    { titulo: 'Lotes', valor: (l) => String(l.qtdLotes), n: true },
    { titulo: 'Data', valor: (l) => fmtData(l.data) },
    { titulo: 'Status', valor: (l) => l.status },
  ];

  gerar(): void {
    if (!this.dataInicio() || !this.dataFim()) return;
    this.carregando.set(true);
    this.relatorios.boletimProducao(this.dataInicio(), this.dataFim())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (r) => { this.linhas.set(r); this.gerado.set(true); this.carregando.set(false); },
        error: () => { this.linhas.set([]); this.gerado.set(true); this.carregando.set(false); },
      });
  }

  private subtitulo(): string { return `Período ${this.dataInicio()} a ${this.dataFim()} — ${this.linhas().length} OP(s)`; }
  exportar(): void { exportarCsvRelatorio('Boletim de Produção', this.cols, this.linhas()); }
  imprimir(): void { imprimirRelatorio('Boletim de Produção', this.subtitulo(), this.cols, this.linhas()); }
}
