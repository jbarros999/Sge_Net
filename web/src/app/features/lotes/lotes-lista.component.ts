import { Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DestroyRef } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { AuthService } from '../../core/auth.service';
import { LoteListItem, LoteResumoItem } from '../../core/models/lote';
import { LotesService } from '../../core/lotes.service';
import { SgeListaComponent } from '../../shared/sge-lista/sge-lista.component';
import { ListaConfig } from '../../shared/sge-lista/sge-lista.types';

/** idRotina de Lotes (_cad_rotinas). */
const ROTINA_LOTES = 125;

/**
 * Tela de Lotes em estilo Master/Detail (como o frmLoteRecto do legado): o mestre é o RESUMO por
 * número de lote; ao selecionar um número, o detalhe abaixo lista as entregas (registros arq_loterecto)
 * daquele número. Clicar numa entrega abre a ficha completa.
 */
@Component({
  selector: 'app-lotes-lista',
  imports: [
    SgeListaComponent, DatePipe, CurrencyPipe,
    MatButtonModule, MatIconModule, MatProgressBarModule, MatTooltipModule,
  ],
  template: `
    <sge-lista [config]="config" />

    @if (numeroSel() !== null) {
      <section class="det">
        <div class="det__cab">
          <h3>Entregas do lote {{ numeroSel() }} <span class="det__cont">({{ entregas().length }})</span></h3>
          <div class="det__acoes">
            @if (podeIncluir) {
              <button mat-stroked-button class="sge-btn-brand-contrast" (click)="novaEntrega()">
                <mat-icon>add</mat-icon> Nova entrega
              </button>
            }
            <button mat-icon-button matTooltip="Fechar" (click)="fechar()"><mat-icon>close</mat-icon></button>
          </div>
        </div>

        @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }

        @if (entregas().length) {
          <table class="det__tab">
            <thead>
              <tr>
                <th>Produtor</th><th>Recebimento</th><th>Colheita</th><th class="n">Valor</th>
                <th><button type="button" class="det__ordem" (click)="alternarOrdemStatus()">Status {{ statusAscendente() ? '↑' : '↓' }}</button></th>
              </tr>
            </thead>
            <tbody>
              @for (e of entregasOrdenadas(); track e.id) {
                <tr (click)="abrir(e)">
                  <td>{{ e.produtor }}</td>
                  <td>{{ (e.dataRecto * 1000) | date:'dd/MM/yyyy' }}</td>
                  <td>{{ (e.dataColheita * 1000) | date:'dd/MM/yyyy' }}</td>
                  <td class="n">{{ e.valorTotal | currency:'BRL':'symbol':'1.2-2' }}</td>
                  <td><span class="chip" [class.chip--aberto]="e.aberto">{{ e.statusDescricao }}</span></td>
                </tr>
              }
            </tbody>
          </table>
        } @else if (!carregando()) {
          <p class="det__vazio">Nenhuma entrega neste lote.</p>
        }
      </section>
    }
  `,
  styles: [`
    .det { margin-top: 1.25rem; border-top: 2px solid var(--sge-brand); padding-top: .75rem; }
    .det__cab { display: flex; align-items: center; justify-content: space-between; }
    .det__cab h3 { margin: 0; color: var(--sge-brand); }
    .det__cont { color: var(--sge-text-muted); font-weight: 400; }
    .det__acoes { display: flex; align-items: center; gap: .5rem; }
    .det__tab { width: 100%; border-collapse: collapse; margin-top: .5rem; font-size: .85rem; }
    .det__tab th, .det__tab td { text-align: left; padding: .2rem .6rem; border-bottom: 1px solid var(--sge-border-subtle); }
    .det__tab th { font-size: .8rem; color: var(--sge-text-secondary); font-weight: 600; background: var(--sge-table-head); }
    .det__tab th.n, .det__tab td.n { text-align: right; }
    .det__ordem { border: 0; padding: 0; background: none; color: inherit; font: inherit; font-weight: inherit; cursor: pointer; }
    .det__tab tbody tr { cursor: pointer; }
    .det__tab tbody tr:nth-child(even) { background: var(--sge-zebra); }
    .det__tab tbody tr:hover { background: #e6e9f6; }
    .chip { padding: .15rem .55rem; border-radius: 12px; background: #eee; font-size: .78rem; font-weight: 600; }
    .chip--aberto { background: #e8f5e9; color: #2e7d32; }
    .det__vazio { color: var(--sge-text-muted); font-style: italic; }
  `],
})
export class LotesListaComponent {
  private readonly lotes = inject(LotesService);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);

  readonly numeroSel = signal<number | null>(null);
  readonly entregas = signal<LoteListItem[]>([]);
  readonly carregando = signal(false);
  readonly statusAscendente = signal(true);
  readonly entregasOrdenadas = computed(() => {
    const direcao = this.statusAscendente() ? 1 : -1;
    return [...this.entregas()].sort((a, b) =>
      a.statusDescricao.localeCompare(b.statusDescricao, 'pt-BR') * direcao || a.id - b.id);
  });
  protected readonly podeIncluir = this.auth.podeIncluir(ROTINA_LOTES);

  readonly config: ListaConfig<LoteResumoItem> = {
    titulo: 'Lotes de Recebimento',
    icone: 'inventory',
    placeholderBusca: 'Número do lote',
    ordenarPorPadrao: 'numero',
    descendentePadrao: true,
    tamanhoPagina: 25,
    colunas: [
      { campo: 'loteNumero', titulo: 'Lote', tipo: 'inteiro' },
      { campo: 'qtdEntregas', titulo: 'Entregas', tipo: 'inteiro', ordenavel: false },
      { campo: 'qtdAbertos', titulo: 'Abertos', tipo: 'inteiro', ordenavel: false },
      { campo: 'valorTotal', titulo: 'Valor total', tipo: 'moeda', ordenavel: false },
      { campo: 'dataInicio', titulo: 'Colheita (início)', tipo: 'data', ordenavel: false },
    ],
    buscar: (filtro) => this.lotes.listarResumo(filtro),
    aoSelecionar: (r) => this.selecionar(r.loteNumero),
    aoNovo: this.podeIncluir ? () => void this.router.navigate(['/lotes', 'novo']) : undefined,
  };

  private selecionar(numero: number): void {
    this.numeroSel.set(numero);
    this.carregando.set(true);
    this.entregas.set([]);
    this.lotes.listarPorNumero(numero).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (page) => { this.entregas.set(page.itens); this.carregando.set(false); },
      error: () => this.carregando.set(false),
    });
  }

  fechar(): void { this.numeroSel.set(null); this.entregas.set([]); }
  alternarOrdemStatus(): void { this.statusAscendente.update((ascendente) => !ascendente); }
  abrir(e: LoteListItem): void { void this.router.navigate(['/lotes', e.id]); }
  novaEntrega(): void {
    void this.router.navigate(['/lotes', 'novo'], { queryParams: { numero: this.numeroSel() } });
  }
}
