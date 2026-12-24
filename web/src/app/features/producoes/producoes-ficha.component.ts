import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ItemLookup } from '../../core/models/item-lookup';
import { LoteCandidato, ProducaoDetalhe } from '../../core/models/producao';
import { AuthService } from '../../core/auth.service';
import { LookupsService } from '../../core/lookups.service';
import { ProducoesService } from '../../core/producoes.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';
import { SgeEnterNextDirective } from '../../shared/sge-ficha/sge-enter-next.directive';
import { SgeDecimalInputDirective } from '../../shared/sge-decimal-input.directive';

/** Linha de consumo: um lote candidato + quanto (kg) o operador vai consumir. */
interface LinhaConsumo {
  cand: LoteCandidato;
  produzida: number;
}

/**
 * Baixa de Produção (o motor agro): escolhe o produto acabado + quanto produzir → o sistema lista os
 * lotes de matéria-prima da composição, sugere o consumo (qtde a produzir × peso do item) e o operador
 * ajusta; ao baixar, consome os lotes e dá entrada do PA no estoque. Em modo :id, mostra a OP read-only.
 */
@Component({
  selector: 'app-producoes-ficha',
  imports: [
    RouterLink, FormsModule, DecimalPipe, SgePageHeaderComponent, SgeEnterNextDirective,
    MatButtonModule, MatIconModule, MatProgressBarModule, MatTooltipModule,
    MatFormFieldModule, MatSelectModule, MatInputModule, SgeDecimalInputDirective,
  ],
  template: `
    <sge-page-header [titulo]="modo() === 'novo' ? 'Baixa de produção' : ('OP ' + (op()?.id ?? ''))" icone="precision_manufacturing">
      <a mat-icon-button routerLink="/producoes" aria-label="Voltar à lista" matTooltip="Voltar">
        <mat-icon>arrow_back</mat-icon>
      </a>
    </sge-page-header>

    <div class="ficha-page" sgeEnterNext>
      @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }
      @if (erros().length) { <div class="erros">@for (e of erros(); track e) { <p>{{ e }}</p> }</div> }

      @if (modo() === 'novo') {
        <section class="cab">
          <mat-form-field appearance="outline" class="c-pa">
            <mat-label>Produto acabado</mat-label>
            <mat-select [ngModel]="idProduto()" (ngModelChange)="selecionarProduto($event)">
              @for (p of produtos(); track p.id) { <mat-option [value]="p.id">{{ p.descricao }}</mat-option> }
            </mat-select>
          </mat-form-field>
          <mat-form-field appearance="outline" class="c-num">
            <mat-label>Qtde a produzir</mat-label>
            <input matInput type="text" inputmode="decimal" sgeDecimalInput min="0" [ngModel]="quantPedida()" (ngModelChange)="setQuantPedida($event)" />
          </mat-form-field>
          <mat-form-field appearance="outline" class="c-num">
            <mat-label>Qtde produzida (baixa)</mat-label>
            <input matInput type="text" inputmode="decimal" sgeDecimalInput min="0" [(ngModel)]="quantBaixa" />
          </mat-form-field>
          <mat-form-field appearance="outline" class="c-obs">
            <mat-label>Observação</mat-label>
            <input matInput [(ngModel)]="observacao" />
          </mat-form-field>
        </section>

        <section class="itens">
          <h3>Lotes de matéria-prima <span class="hint">(consumo sugerido = qtde a produzir × peso do item; ajuste a coluna “Produzida”)</span></h3>
          @if (idProduto() && linhas().length === 0 && !carregando()) {
            <p class="vazio">Nenhum lote aberto disponível para a composição deste produto.</p>
          }
          @if (linhas().length) {
            <table class="grade">
              <thead>
                <tr>
                  <th>Lote</th><th>Matéria-prima</th><th>Produtor</th>
                  <th class="n">Disp. (kg)</th><th class="n">Sugerido (kg)</th><th class="n">Produzida (kg)</th><th class="n">Perda (kg)</th>
                </tr>
              </thead>
              <tbody>
                @for (l of linhas(); track l.cand.idLoteRecto + '-' + l.cand.idProduto; let i = $index) {
                  <tr [class.excede]="l.produzida + perda(l) > l.cand.disponivelKg + 0.001">
                    <td>{{ l.cand.loteNumero }}</td>
                    <td>{{ l.cand.produto }}</td>
                    <td>{{ l.cand.produtor }}</td>
                    <td class="n">{{ l.cand.disponivelKg | number:'1.2-2' }}</td>
                    <td class="n">{{ sugerido(l.cand) | number:'1.2-2' }}</td>
                    <td class="n">
                      <input class="cel" type="text" inputmode="decimal" sgeDecimalInput min="0" [ngModel]="l.produzida" (ngModelChange)="setProduzida(i, $event)" />
                    </td>
                    <td class="n perda">{{ perda(l) | number:'1.2-2' }}</td>
                  </tr>
                }
              </tbody>
            </table>
          }
        </section>

        <div class="ficha-page__acoes">
          @if (podeIncluir) {
            <button mat-flat-button class="sge-btn-brand" [disabled]="salvando() || !linhas().length" (click)="baixar()">
              <mat-icon>save</mat-icon> Baixar produção
            </button>
          }
          <button mat-stroked-button routerLink="/producoes"><mat-icon>arrow_back</mat-icon> Voltar à lista</button>
        </div>
      } @else if (op(); as o) {
        <section class="cab cab--ro">
          <div><span class="rot">Produto</span><strong>{{ o.codigoProduto }} — {{ o.produto }}</strong></div>
          <div><span class="rot">A produzir</span><strong>{{ o.quantPedida | number:'1.2-2' }}</strong></div>
          <div><span class="rot">Produzido</span><strong>{{ o.quantBaixa | number:'1.2-2' }}</strong></div>
          <div><span class="rot">Data</span><strong>{{ o.dataBaixa || o.dataCadastro }}</strong></div>
          <div><span class="rot">Status</span><span class="chip">{{ o.idStatus === 221 ? 'Produzido' : o.idStatus === 222 ? 'Cancelado' : 'Aberto' }}</span></div>
        </section>
        <section class="itens">
          <h3>Lotes consumidos</h3>
          <table class="grade">
            <thead><tr><th>Lote</th><th>Matéria-prima</th><th>Produtor</th><th class="n">Disp. (kg)</th><th class="n">Produzida (kg)</th></tr></thead>
            <tbody>
              @for (it of o.itens; track it.idLoteRecto + '-' + it.idProduto) {
                <tr>
                  <td>{{ it.loteNumero }}</td><td>{{ it.produto }}</td><td>{{ it.produtor }}</td>
                  <td class="n">{{ it.quantDisponivel | number:'1.2-2' }}</td><td class="n">{{ it.quantProduzida | number:'1.2-2' }}</td>
                </tr>
              }
            </tbody>
          </table>
        </section>
        <div class="ficha-page__acoes">
          <button mat-stroked-button routerLink="/producoes"><mat-icon>arrow_back</mat-icon> Voltar à lista</button>
          @if (podeIncluir) { <button mat-stroked-button routerLink="/producoes/novo"><mat-icon>add</mat-icon> Nova baixa</button> }
          @if (o.idStatus === 221 && podeExcluir) {
            <button mat-stroked-button color="warn" [disabled]="salvando()" (click)="cancelar(o.id)">
              <mat-icon>block</mat-icon> Cancelar produção
            </button>
          }
        </div>
      }
    </div>
  `,
  styles: [`
    .ficha-page { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .ficha-page__acoes { display: flex; gap: .5rem; flex-wrap: wrap; }
    .erros { background: #fdecea; border: 1px solid #f5c6cb; border-radius: 6px; padding: .5rem 1rem; color: #842029; }
    .erros p { margin: .15rem 0; }
    .cab { display: grid; grid-template-columns: minmax(280px, 2fr) 160px 160px minmax(200px, 1fr); gap: .25rem .75rem; align-items: start; }
    .cab mat-form-field { width: 100%; }
    @media (max-width: 900px) { .cab { grid-template-columns: 1fr 1fr; } }
    .cab--ro { display: flex; flex-wrap: wrap; gap: 1.5rem; }
    .cab--ro .rot { display: block; font-size: .72rem; color: rgba(0,0,0,.55); text-transform: uppercase; }
    .itens h3 { margin: 0 0 .25rem; color: var(--sge-brand, #283593); }
    .hint { font-weight: 400; font-size: .8rem; color: rgba(0,0,0,.55); }
    .grade { width: 100%; border-collapse: collapse; font-size: .85rem; }
    .grade th, .grade td { text-align: left; padding: .15rem .5rem; border-bottom: 1px solid #edeef3; }
    .grade th { font-size: .8rem; color: rgba(0,0,0,.72); font-weight: 600; background: #eef0f8; }
    .grade th.n, .grade td.n { text-align: right; }
    .grade tbody tr:nth-child(even) { background: #f6f7fb; }
    .grade tr.excede td { background: #fdecea; }
    .grade td.perda { color: #b26a00; }
    .cel { width: 100px; text-align: right; border: 1px solid #cfd2e0; border-radius: 4px; padding: 2px 5px; font: inherit; }
    .cel:focus { outline: 2px solid var(--sge-brand, #283593); outline-offset: -1px; }
    .chip { padding: .15rem .55rem; border-radius: 12px; background: #e8f5e9; color: #2e7d32; font-size: .78rem; font-weight: 600; }
    .vazio { color: rgba(0,0,0,.55); font-style: italic; }
  `],
})
export class ProducoesFichaComponent {
  private readonly producoes = inject(ProducoesService);
  private readonly lookups = inject(LookupsService);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snack = inject(MatSnackBar);
  private readonly auth = inject(AuthService);

  private readonly rotina = 124;
  protected readonly podeIncluir = this.auth.podeIncluir(this.rotina);
  protected readonly podeExcluir = this.auth.podeExcluir(this.rotina);

  readonly produtos = signal<ItemLookup[]>([]);
  readonly idProduto = signal<number | null>(null);
  readonly quantPedida = signal(0);
  readonly quantBaixa = signal(0);
  readonly observacao = signal('');
  readonly linhas = signal<LinhaConsumo[]>([]);

  readonly modo = signal<'novo' | 'ver'>('novo');
  readonly op = signal<ProducaoDetalhe | null>(null);
  readonly carregando = signal(false);
  readonly salvando = signal(false);
  readonly erros = signal<string[]>([]);

  sugerido(c: LoteCandidato): number { return (Number(this.quantPedida()) || 0) * (Number(c.pesoItem) || 0); }
  perda(l: LinhaConsumo): number { return Math.max(0, this.sugerido(l.cand) - (Number(l.produzida) || 0)); }

  constructor() {
    this.lookups.produtos().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((ps) => this.produtos.set(ps));

    this.rota.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((pm) => {
      this.erros.set([]);
      const idStr = pm.get('id');
      if (!idStr) {
        this.modo.set('novo');
        this.op.set(null);
        this.idProduto.set(null);
        this.quantPedida.set(0);
        this.quantBaixa.set(0);
        this.observacao.set('');
        this.linhas.set([]);
        return;
      }
      this.carregar(Number(idStr));
    });
  }

  selecionarProduto(idProduto: number): void {
    this.idProduto.set(idProduto);
    this.linhas.set([]);
    if (!idProduto) return;
    this.carregando.set(true);
    this.producoes.lotesCandidatos(idProduto).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (cands) => {
        this.linhas.set(cands.map((c) => ({ cand: c, produzida: this.sugeridoClamp(c) })));
        this.carregando.set(false);
      },
      error: () => this.carregando.set(false),
    });
  }

  setQuantPedida(v: number): void {
    this.quantPedida.set(v);
    // Re-sugere o consumo de cada lote ao mudar a meta (operador ainda pode ajustar).
    this.linhas.update((arr) => arr.map((l) => ({ ...l, produzida: this.sugeridoClamp(l.cand) })));
  }

  setProduzida(indice: number, valor: number): void {
    this.linhas.update((arr) => arr.map((l, i) => (i === indice ? { ...l, produzida: valor } : l)));
  }

  private sugeridoClamp(c: LoteCandidato): number {
    const s = (Number(this.quantPedida()) || 0) * (Number(c.pesoItem) || 0);
    return Math.min(s, Number(c.disponivelKg) || 0);
  }

  baixar(): void {
    this.erros.set([]);
    this.salvando.set(true);
    const dados = {
      idProduto: this.idProduto() ?? 0,
      quantPedida: this.quantPedida(),
      quantBaixa: this.quantBaixa(),
      observacao: this.observacao(),
      itens: this.linhas()
        .filter((l) => (Number(l.produzida) || 0) > 0)
        .map((l) => ({
          idLoteRecto: l.cand.idLoteRecto, idProduto: l.cand.idProduto, idUnidade: l.cand.idUnidade,
          quantDisponivel: l.cand.disponivelKg, quantProduzida: l.produzida,
          pesoLote: l.cand.pesoLote, qtdePerda: this.perda(l),
        })),
    };
    this.producoes.baixar(dados).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (o) => {
        this.salvando.set(false);
        this.snack.open(`Produção baixada (OP ${o.id}).`, 'OK', { duration: 3500 });
        void this.router.navigate(['/producoes', o.id]);
      },
      error: (err: HttpErrorResponse) => {
        this.salvando.set(false);
        this.erros.set(this.extrairErros(err));
      },
    });
  }

  cancelar(id: number): void {
    if (!confirm('Cancelar esta produção? O consumo dos lotes e a entrada do produto no estoque serão estornados.')) return;
    this.erros.set([]);
    this.salvando.set(true);
    this.producoes.cancelar(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.salvando.set(false);
        this.snack.open('Produção cancelada e estornada.', 'OK', { duration: 3500 });
        this.carregar(id);
      },
      error: (err: HttpErrorResponse) => {
        this.salvando.set(false);
        this.erros.set(this.extrairErros(err));
      },
    });
  }

  private carregar(id: number): void {
    this.modo.set('ver');
    this.carregando.set(true);
    this.op.set(null);
    this.producoes.obter(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (o) => { this.op.set(o); this.carregando.set(false); },
      error: () => {
        this.carregando.set(false);
        this.snack.open('OP não encontrada.', 'OK', { duration: 4000 });
      },
    });
  }

  private extrairErros(err: HttpErrorResponse): string[] {
    const corpo = err.error;
    if (corpo?.erros && Array.isArray(corpo.erros)) return corpo.erros;
    if (corpo?.errors && typeof corpo.errors === 'object') {
      return Object.values(corpo.errors as Record<string, string[]>).flat();
    }
    return ['Não foi possível baixar a produção.'];
  }
}
