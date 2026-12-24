import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ItemLookup } from '../../core/models/item-lookup';
import { AuthService } from '../../core/auth.service';
import { LookupsService } from '../../core/lookups.service';
import { EstoqueService, MovimentoEstoqueItem, SaldoProduto } from '../../core/estoque.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';
import { SgeEnterNextDirective } from '../../shared/sge-ficha/sge-enter-next.directive';
import { SgeDecimalInputDirective } from '../../shared/sge-decimal-input.directive';

type Operacao = 'entrada' | 'saida' | 'quebra';

/**
 * Movimento manual de estoque (rotina 29). Escolhe o produto → mostra saldo/custo → lança
 * Entrada/Saída/Quebra com justificativa. Saída/Quebra não pode exceder o saldo (estoque não fica
 * negativo). Mostra o extrato (razonete) dos últimos movimentos do produto.
 */
@Component({
  selector: 'app-estoque-movimento',
  imports: [
    FormsModule, DecimalPipe, DatePipe, SgePageHeaderComponent, SgeEnterNextDirective,
    MatButtonModule, MatIconModule, MatProgressBarModule,
    MatFormFieldModule, MatSelectModule, MatInputModule, SgeDecimalInputDirective,
  ],
  template: `
    <sge-page-header titulo="Movimento de estoque" icone="inventory_2" />

    <div class="ficha-page" sgeEnterNext>
      @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }
      @if (erros().length) { <div class="erros">@for (e of erros(); track e) { <p>{{ e }}</p> }</div> }

      <section class="cab">
        <mat-form-field appearance="outline" class="c-prod">
          <mat-label>Produto</mat-label>
          <mat-select [ngModel]="idProduto()" (ngModelChange)="selecionarProduto($event)">
            @for (p of produtos(); track p.id) { <mat-option [value]="p.id">{{ p.descricao }}</mat-option> }
          </mat-select>
        </mat-form-field>

        @if (saldo(); as s) {
          <div class="saldo">
            <div><span class="rot">Estoque atual</span><strong [class.neg]="s.quantEstoque < 0">{{ s.quantEstoque | number:'1.2-2' }} {{ s.unidade }}</strong></div>
            <div><span class="rot">Custo médio</span><strong>{{ s.custoMedio | number:'1.2-2' }}</strong></div>
          </div>
        }
      </section>

      @if (saldo()) {
        <section class="mov">
          <mat-form-field appearance="outline" class="c-op">
            <mat-label>Operação</mat-label>
            <mat-select [(ngModel)]="operacao">
              <mat-option value="entrada">Entrada</mat-option>
              <mat-option value="saida">Saída</mat-option>
              <mat-option value="quebra">Quebra</mat-option>
            </mat-select>
          </mat-form-field>

          <mat-form-field appearance="outline" class="c-num">
            <mat-label>Quantidade</mat-label>
            <input matInput type="text" inputmode="decimal" sgeDecimalInput min="0" [(ngModel)]="quantidade" />
          </mat-form-field>

          @if (operacao() === 'entrada') {
            <mat-form-field appearance="outline" class="c-num">
              <mat-label>Custo médio (correção, opcional)</mat-label>
              <input matInput type="text" inputmode="decimal" sgeDecimalInput min="0" [(ngModel)]="custoMedio" />
            </mat-form-field>
          }

          <mat-form-field appearance="outline" class="c-doc">
            <mat-label>Documento</mat-label>
            <input matInput [(ngModel)]="documento" />
          </mat-form-field>

          <mat-form-field appearance="outline" class="c-just">
            <mat-label>Justificativa</mat-label>
            <input matInput [(ngModel)]="justificativa" />
          </mat-form-field>
        </section>

        <div class="ficha-page__acoes">
          @if (podeIncluir) {
            <button mat-flat-button class="sge-btn-brand" [disabled]="salvando()" (click)="lancar()">
              <mat-icon>save</mat-icon> Lançar movimento
            </button>
          }
        </div>

        <section class="itens">
          <h3>Últimos movimentos</h3>
          @if (movimentos().length === 0) { <p class="vazio">Sem movimentos para este produto.</p> }
          @if (movimentos().length) {
            <table class="grade">
              <thead>
                <tr><th>Data</th><th>Documento</th><th class="n">Entrada</th><th class="n">Saída</th><th class="n">Saldo</th><th>Justificativa</th></tr>
              </thead>
              <tbody>
                @for (m of movimentos(); track $index) {
                  <tr>
                    <td>{{ m.data ? ((m.data * 1000) | date:'dd/MM/yy HH:mm') : '—' }}</td>
                    <td>{{ m.documento }}</td>
                    <td class="n">{{ m.entrada ? (m.entrada | number:'1.2-2') : '' }}</td>
                    <td class="n">{{ m.saida ? (m.saida | number:'1.2-2') : '' }}</td>
                    <td class="n">{{ m.saldoAtual | number:'1.2-2' }}</td>
                    <td>{{ m.justificativa }}</td>
                  </tr>
                }
              </tbody>
            </table>
          }
        </section>
      }
    </div>
  `,
  styles: [`
    .ficha-page { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .erros { background: #fdecea; color: #b71c1c; border: 1px solid #f5c6cb; border-radius: 8px; padding: .5rem 1rem; }
    .erros p { margin: .2rem 0; }
    .cab { display: flex; gap: 1rem; align-items: center; flex-wrap: wrap; }
    .c-prod { min-width: 22rem; flex: 1; }
    .saldo { display: flex; gap: 2rem; padding: .5rem 1rem; background: #f6f7fb; border-radius: 8px; }
    .saldo .rot { display: block; font-size: .75rem; color: rgba(0,0,0,.55); }
    .saldo strong { font-size: 1.15rem; }
    .saldo .neg { color: #b71c1c; }
    .mov { display: flex; gap: 1rem; flex-wrap: wrap; align-items: baseline; }
    .c-op { width: 10rem; } .c-num { width: 12rem; } .c-doc { width: 12rem; } .c-just { flex: 1; min-width: 16rem; }
    .grade { width: 100%; border-collapse: collapse; font-size: .85rem; }
    .grade th, .grade td { border: 1px solid #edeef3; padding: .25rem .5rem; }
    .grade thead th { background: #eef0f8; font-weight: 600; text-align: left; }
    .grade tbody tr:nth-child(even) { background: #f6f7fb; }
    .grade .n { text-align: right; }
    .vazio { color: rgba(0,0,0,.55); font-style: italic; }
  `],
})
export class EstoqueMovimentoComponent {
  private readonly estoque = inject(EstoqueService);
  private readonly lookups = inject(LookupsService);
  private readonly snack = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);
  private readonly auth = inject(AuthService);

  protected readonly rotina = 29;
  protected readonly podeIncluir = this.auth.podeIncluir(this.rotina);

  readonly produtos = signal<ItemLookup[]>([]);
  readonly idProduto = signal<number | null>(null);
  readonly saldo = signal<SaldoProduto | null>(null);
  readonly movimentos = signal<MovimentoEstoqueItem[]>([]);
  readonly carregando = signal(false);
  readonly salvando = signal(false);
  readonly erros = signal<string[]>([]);

  // Campos do form (ngModel).
  readonly operacao = signal<Operacao>('entrada');
  quantidade: number | null = null;
  custoMedio: number | null = null;
  documento = '';
  justificativa = '';

  constructor() {
    this.lookups.produtos().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((ps) => this.produtos.set(ps));
  }

  selecionarProduto(id: number): void {
    this.idProduto.set(id);
    this.erros.set([]);
    this.recarregar(id);
  }

  lancar(): void {
    const id = this.idProduto();
    if (id == null) return;
    this.erros.set([]);
    this.salvando.set(true);
    this.estoque.movimentar({
      operacao: this.operacao(),
      idProduto: id,
      quantidade: Number(this.quantidade) || 0,
      custoMedio: this.operacao() === 'entrada' && this.custoMedio != null ? Number(this.custoMedio) : null,
      documento: this.documento,
      justificativa: this.justificativa,
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (s) => {
        this.salvando.set(false);
        this.saldo.set(s);
        this.snack.open(`Movimento lançado. Saldo: ${s.quantEstoque}.`, 'OK', { duration: 3000 });
        this.quantidade = null; this.custoMedio = null; this.documento = ''; this.justificativa = '';
        this.estoque.movimentos(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe((m) => this.movimentos.set(m));
      },
      error: (err: HttpErrorResponse) => {
        this.salvando.set(false);
        this.erros.set(this.extrairErros(err));
      },
    });
  }

  private recarregar(id: number): void {
    this.carregando.set(true);
    this.saldo.set(null);
    this.estoque.saldo(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (s) => { this.saldo.set(s); this.carregando.set(false); },
      error: () => { this.carregando.set(false); this.snack.open('Produto não encontrado.', 'OK', { duration: 4000 }); },
    });
    this.estoque.movimentos(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe((m) => this.movimentos.set(m));
  }

  private extrairErros(err: HttpErrorResponse): string[] {
    const corpo = err.error;
    if (corpo?.erros && Array.isArray(corpo.erros)) return corpo.erros;
    if (corpo?.errors && typeof corpo.errors === 'object') return Object.values(corpo.errors as Record<string, string[]>).flat();
    return ['Não foi possível lançar o movimento.'];
  }
}
