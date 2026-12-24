import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { ItemLookup } from '../../core/models/item-lookup';
import { LookupsService } from '../../core/lookups.service';
import { EstoqueMovimento, RelatoriosService } from '../../core/relatorios.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';
import { ColRelatorio, exportarCsvRelatorio, imprimirRelatorio } from '../../shared/relatorio-print';

const fmtData = (u: number) => (u > 0 ? new Date(u * 1000).toLocaleDateString('pt-BR') : '');
const fmtNum = (n: number) => Number(n).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

@Component({
  selector: 'app-estoque-movimento',
  imports: [
    FormsModule, DatePipe, DecimalPipe, SgePageHeaderComponent,
    MatButtonModule, MatIconModule, MatProgressBarModule, MatFormFieldModule, MatInputModule, MatSelectModule,
  ],
  template: `
    <sge-page-header titulo="Estoque — Movimento" icone="sync_alt" />
    <div class="rel">
      <section class="filtro">
        <mat-form-field appearance="outline" class="prod"><mat-label>Produto</mat-label>
          <mat-select [(ngModel)]="idProduto">
            @for (p of produtos(); track p.id) { <mat-option [value]="p.id">{{ p.descricao }}</mat-option> }
          </mat-select></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Data inicial</mat-label><input matInput type="date" [(ngModel)]="dataInicio" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Data final</mat-label><input matInput type="date" [(ngModel)]="dataFim" /></mat-form-field>
        <button mat-flat-button class="sge-btn-brand" [disabled]="carregando() || !idProduto() || !dataInicio() || !dataFim()" (click)="gerar()"><mat-icon>search</mat-icon> Gerar</button>
        @if (linhas().length) {
          <button mat-stroked-button (click)="exportar()"><mat-icon>download</mat-icon> CSV</button>
          <button mat-stroked-button (click)="imprimir()"><mat-icon>print</mat-icon> Imprimir</button>
        }
      </section>
      @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }
      @if (gerado()) {
        <table class="grade">
          <thead><tr><th>Data</th><th>Documento</th><th>Histórico</th><th class="n">Entrada</th><th class="n">Saída</th><th class="n">Saldo</th></tr></thead>
          <tbody>
            @for (l of linhas(); track $index) {
              <tr><td>{{ (l.data * 1000) | date:'dd/MM/yyyy' }}</td><td>{{ l.documento }}</td><td>{{ l.justificativa }}</td>
              <td class="n">{{ l.entrada | number:'1.2-2' }}</td><td class="n">{{ l.saida | number:'1.2-2' }}</td><td class="n forte">{{ l.saldoAtual | number:'1.2-2' }}</td></tr>
            } @empty { <tr><td colspan="6" class="vazio">Sem movimento no período.</td></tr> }
          </tbody>
        </table>
      } @else { <p class="dica">Escolha o produto e o período e clique em “Gerar”.</p> }
    </div>
  `,
  styles: [`
    .rel { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .filtro { display: flex; gap: 1rem; align-items: center; flex-wrap: wrap; } .prod { min-width: 280px; }
    .grade { width: 100%; border-collapse: collapse; font-size: .85rem; }
    .grade th, .grade td { text-align: left; padding: .25rem .6rem; border-bottom: 1px solid #edeef3; }
    .grade th { font-size: .8rem; color: rgba(0,0,0,.72); font-weight: 600; background: #eef0f8; }
    .grade th.n, .grade td.n { text-align: right; } .grade td.forte { font-weight: 600; }
    .grade tbody tr:nth-child(even) { background: #f6f7fb; }
    .vazio, .dica { color: rgba(0,0,0,.55); font-style: italic; }
  `],
})
export class EstoqueMovimentoComponent {
  private readonly relatorios = inject(RelatoriosService);
  private readonly lookups = inject(LookupsService);
  private readonly destroyRef = inject(DestroyRef);

  readonly produtos = signal<ItemLookup[]>([]);
  readonly idProduto = signal<number | null>(null);
  readonly dataInicio = signal('');
  readonly dataFim = signal('');
  readonly carregando = signal(false);
  readonly gerado = signal(false);
  readonly linhas = signal<EstoqueMovimento[]>([]);

  private readonly cols: ColRelatorio<EstoqueMovimento>[] = [
    { titulo: 'Data', valor: (l) => fmtData(l.data) },
    { titulo: 'Documento', valor: (l) => l.documento },
    { titulo: 'Histórico', valor: (l) => l.justificativa },
    { titulo: 'Entrada', valor: (l) => fmtNum(l.entrada), n: true },
    { titulo: 'Saída', valor: (l) => fmtNum(l.saida), n: true },
    { titulo: 'Saldo', valor: (l) => fmtNum(l.saldoAtual), n: true },
  ];

  constructor() {
    this.lookups.produtos().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((ps) => this.produtos.set(ps));
  }

  gerar(): void {
    if (!this.idProduto() || !this.dataInicio() || !this.dataFim()) return;
    this.carregando.set(true);
    this.relatorios.estoqueMovimento(this.idProduto()!, this.dataInicio(), this.dataFim())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (r) => { this.linhas.set(r); this.gerado.set(true); this.carregando.set(false); },
        error: () => { this.linhas.set([]); this.gerado.set(true); this.carregando.set(false); },
      });
  }

  private nomeProduto(): string { return this.produtos().find((p) => p.id === this.idProduto())?.descricao ?? ''; }
  private subtitulo(): string { return `${this.nomeProduto()} — ${this.dataInicio()} a ${this.dataFim()}`; }
  exportar(): void { exportarCsvRelatorio('Estoque Movimento', this.cols, this.linhas()); }
  imprimir(): void { imprimirRelatorio('Estoque — Movimento', this.subtitulo(), this.cols, this.linhas()); }
}
