import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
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
import { ItemPreco } from '../../core/models/tabela-preco';
import { AuthService } from '../../core/auth.service';
import { LookupsService } from '../../core/lookups.service';
import { TabelasPrecoService } from '../../core/tabelas-preco.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';
import { SgeEnterNextDirective } from '../../shared/sge-ficha/sge-enter-next.directive';
import { SgeDecimalInputDirective } from '../../shared/sge-decimal-input.directive';

/**
 * Ficha de Tabela de Preço (clsTabPrecos): cabeçalho (código/descrição/categoria/margens) + itens por
 * produto. A categoria filtra o seletor de produtos (carrega os produtos da categoria como itens). Os
 * preços derivam de custo × (1 + margem/100) — botão "Recalcular pela margem" aplica em lote (fiel ao legado).
 */
@Component({
  selector: 'app-tabelas-preco-ficha',
  imports: [
    RouterLink, FormsModule, SgePageHeaderComponent, SgeEnterNextDirective,
    MatButtonModule, MatIconModule, MatProgressBarModule, MatTooltipModule,
    MatFormFieldModule, MatSelectModule, MatInputModule, SgeDecimalInputDirective,
  ],
  template: `
    <sge-page-header [titulo]="modo() === 'novo' ? 'Nova tabela de preço' : 'Tabela de preço'" icone="sell">
      <a mat-icon-button routerLink="/tabelas-preco" matTooltip="Voltar"><mat-icon>arrow_back</mat-icon></a>
    </sge-page-header>

    <div class="ficha-page" sgeEnterNext>
      @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }
      @if (erros().length) { <div class="erros">@for (e of erros(); track e) { <p>{{ e }}</p> }</div> }

      <section class="cab">
        <mat-form-field appearance="outline" class="c-cod"><mat-label>Código</mat-label>
          <input matInput [(ngModel)]="codigo" /></mat-form-field>
        <mat-form-field appearance="outline" class="c-desc"><mat-label>Descrição</mat-label>
          <input matInput [(ngModel)]="descricao" /></mat-form-field>
        <mat-form-field appearance="outline" class="c-num"><mat-label>Margem venda %</mat-label>
          <input matInput type="text" inputmode="decimal" sgeDecimalInput [(ngModel)]="margemVenda" /></mat-form-field>
        <mat-form-field appearance="outline" class="c-num"><mat-label>Margem mín %</mat-label>
          <input matInput type="text" inputmode="decimal" sgeDecimalInput [(ngModel)]="margemMinima" /></mat-form-field>
        <mat-form-field appearance="outline" class="c-num"><mat-label>Margem máx %</mat-label>
          <input matInput type="text" inputmode="decimal" sgeDecimalInput [(ngModel)]="margemMaxima" /></mat-form-field>
      </section>

      <section class="itens">
        <div class="itens__cab">
          <h3>Produtos / Preços <span class="hint">({{ itens().length }})</span></h3>
          <div class="itens__acoes">
            <mat-form-field appearance="outline" class="c-cat">
              <mat-label>Categoria (filtro)</mat-label>
              <mat-select [(ngModel)]="idCategoria">
                @for (c of categorias(); track c.id) { <mat-option [value]="c.id">{{ c.descricao }}</mat-option> }
              </mat-select>
            </mat-form-field>
            <button mat-stroked-button class="sge-btn-brand-contrast" [disabled]="!idCategoria()" (click)="carregarProdutos()">
              <mat-icon>download</mat-icon> Carregar produtos
            </button>
            <button mat-stroked-button [disabled]="!itens().length" (click)="recalcular()">
              <mat-icon>calculate</mat-icon> Recalcular pela margem
            </button>
          </div>
        </div>

        @if (itens().length) {
          <table class="grade">
            <thead>
              <tr><th>Cód.</th><th>Produto</th><th class="n">Custo médio</th><th class="n">Pç. venda</th><th class="n">Pç. mínimo</th><th class="n">Pç. máximo</th><th class="a"></th></tr>
            </thead>
            <tbody>
              @for (it of itens(); track it.idProduto; let i = $index) {
                <tr>
                  <td>{{ it.codigoProduto }}</td>
                  <td>{{ it.produto }}</td>
                  <td class="n"><input class="cel" type="text" inputmode="decimal" sgeDecimalInput [ngModel]="it.custoMedio" (ngModelChange)="set(i, 'custoMedio', $event)" /></td>
                  <td class="n"><input class="cel" type="text" inputmode="decimal" sgeDecimalInput [ngModel]="it.precoVenda" (ngModelChange)="set(i, 'precoVenda', $event)" /></td>
                  <td class="n"><input class="cel" type="text" inputmode="decimal" sgeDecimalInput [ngModel]="it.precoMinimo" (ngModelChange)="set(i, 'precoMinimo', $event)" /></td>
                  <td class="n"><input class="cel" type="text" inputmode="decimal" sgeDecimalInput [ngModel]="it.precoMaximo" (ngModelChange)="set(i, 'precoMaximo', $event)" /></td>
                  <td class="a"><button mat-icon-button matTooltip="Remover" (click)="remover(i)"><mat-icon>delete</mat-icon></button></td>
                </tr>
              }
            </tbody>
          </table>
        } @else {
          <p class="vazio">Escolha uma categoria e clique em “Carregar produtos” (ou abra uma tabela existente).</p>
        }
      </section>

      <div class="ficha-page__acoes">
        @if (podeSalvar()) {
          <button mat-flat-button class="sge-btn-brand" [disabled]="salvando()" (click)="salvar()"><mat-icon>save</mat-icon> Salvar</button>
        }
        <button mat-stroked-button routerLink="/tabelas-preco"><mat-icon>arrow_back</mat-icon> Voltar</button>
        @if (auth.podeIncluir(rotina)) { <button mat-stroked-button (click)="novo()"><mat-icon>add</mat-icon> Novo</button> }
        @if (modo() === 'edicao' && auth.podeExcluir(rotina)) { <button mat-stroked-button color="warn" (click)="inativar()"><mat-icon>block</mat-icon> Inativar</button> }
      </div>
    </div>
  `,
  styles: [`
    .ficha-page { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .ficha-page__acoes { display: flex; gap: .5rem; flex-wrap: wrap; }
    .erros { background: #fdecea; border: 1px solid #f5c6cb; border-radius: 6px; padding: .5rem 1rem; color: #842029; }
    .erros p { margin: .15rem 0; }
    .cab { display: grid; grid-template-columns: 130px minmax(220px, 1fr) 140px 140px 140px; gap: .25rem .75rem; align-items: start; }
    .cab mat-form-field { width: 100%; }
    @media (max-width: 900px) { .cab { grid-template-columns: 1fr 1fr; } }
    .c-cat { width: 240px; }
    .itens__cab { display: flex; align-items: center; justify-content: space-between; gap: 1rem; flex-wrap: wrap; }
    .itens__cab h3 { margin: 0; color: var(--sge-brand, #283593); }
    .hint { font-weight: 400; color: rgba(0,0,0,.5); }
    .itens__acoes { display: flex; align-items: center; gap: .5rem; flex-wrap: wrap; }
    .grade { width: 100%; border-collapse: collapse; font-size: .85rem; }
    .grade th, .grade td { text-align: left; padding: .1rem .4rem; border-bottom: 1px solid #edeef3; }
    .grade th { font-size: .8rem; color: rgba(0,0,0,.72); font-weight: 600; background: #eef0f8; }
    .grade th.n, .grade td.n { text-align: right; } .grade th.a, .grade td.a { width: 48px; text-align: right; }
    .grade td.n { width: 110px; } .grade th.a, .grade td.a { text-align: center; }
    .grade tbody tr:nth-child(even) { background: #f6f7fb; }
    .cel { width: 100px; text-align: right; border: 1px solid #cfd2e0; border-radius: 4px; padding: 2px 5px; font: inherit; }
    .cel:focus { outline: 2px solid var(--sge-brand, #283593); outline-offset: -1px; }
    .grade .a button.mat-mdc-icon-button { width: 30px; height: 30px; padding: 3px; }
    .vazio { color: rgba(0,0,0,.55); font-style: italic; }
  `],
})
export class TabelasPrecoFichaComponent {
  private readonly tabelas = inject(TabelasPrecoService);
  private readonly lookups = inject(LookupsService);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snack = inject(MatSnackBar);
  protected readonly auth = inject(AuthService);

  protected readonly rotina = 79;

  readonly categorias = signal<ItemLookup[]>([]);
  readonly codigo = signal('');
  readonly descricao = signal('');
  readonly idCategoria = signal<number | null>(null);
  readonly margemVenda = signal(0);
  readonly margemMinima = signal(0);
  readonly margemMaxima = signal(0);
  readonly itens = signal<ItemPreco[]>([]);

  readonly modo = signal<'novo' | 'edicao'>('novo');
  readonly tabelaId = signal<number | null>(null);
  readonly carregando = signal(false);
  readonly salvando = signal(false);
  readonly erros = signal<string[]>([]);

  podeSalvar(): boolean {
    return this.modo() === 'novo' ? this.auth.podeIncluir(this.rotina) : this.auth.podeAlterar(this.rotina);
  }

  constructor() {
    this.lookups.categorias().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((cs) => this.categorias.set(cs));

    this.rota.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((pm) => {
      this.erros.set([]);
      const idStr = pm.get('id');
      if (!idStr) {
        this.modo.set('novo');
        this.tabelaId.set(null);
        this.codigo.set(''); this.descricao.set(''); this.idCategoria.set(null);
        this.margemVenda.set(0); this.margemMinima.set(0); this.margemMaxima.set(0);
        this.itens.set([]);
        return;
      }
      this.carregar(Number(idStr));
    });
  }

  carregarProdutos(): void {
    const cat = this.idCategoria();
    if (!cat) return;
    this.carregando.set(true);
    this.tabelas.produtosCategoria(cat).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (prods) => {
        // Mescla: mantém itens já existentes; adiciona os novos da categoria.
        const existentes = new Set(this.itens().map((i) => i.idProduto));
        const novos = prods.filter((p) => !existentes.has(p.idProduto));
        this.itens.update((arr) => [...arr, ...novos]);
        this.carregando.set(false);
      },
      error: () => this.carregando.set(false),
    });
  }

  recalcular(): void {
    const mv = Number(this.margemVenda()) || 0, mn = Number(this.margemMinima()) || 0, mx = Number(this.margemMaxima()) || 0;
    this.itens.update((arr) => arr.map((i) => {
      const c = Number(i.custoMedio) || 0;
      return { ...i, precoVenda: c * (1 + mv / 100), precoMinimo: c * (1 + mn / 100), precoMaximo: c * (1 + mx / 100) };
    }));
  }

  set(indice: number, campo: keyof ItemPreco, valor: number): void {
    this.itens.update((arr) => arr.map((l, i) => (i === indice ? { ...l, [campo]: valor } : l)));
  }
  remover(indice: number): void { this.itens.update((arr) => arr.filter((_, i) => i !== indice)); }

  salvar(): void {
    this.erros.set([]);
    this.salvando.set(true);
    const dados = {
      codigo: this.codigo(), descricao: this.descricao(), idCategoria: this.idCategoria() ?? 0,
      margemVenda: this.margemVenda(), margemMinima: this.margemMinima(), margemMaxima: this.margemMaxima(),
      itens: this.itens().map((i) => ({
        idProduto: i.idProduto, precoVenda: i.precoVenda, precoMinimo: i.precoMinimo,
        precoMaximo: i.precoMaximo, custoMedio: i.custoMedio,
      })),
    };
    const req = this.modo() === 'novo' ? this.tabelas.criar(dados) : this.tabelas.atualizar(this.tabelaId()!, dados);
    req.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (t) => {
        this.salvando.set(false);
        this.snack.open('Tabela de preço salva.', 'OK', { duration: 3000 });
        if (this.modo() === 'novo') void this.router.navigate(['/tabelas-preco', t.id]);
        else this.carregar(t.id);
      },
      error: (err: HttpErrorResponse) => { this.salvando.set(false); this.erros.set(this.extrairErros(err)); },
    });
  }

  novo(): void { void this.router.navigate(['/tabelas-preco', 'novo']); }

  inativar(): void {
    const id = this.tabelaId();
    if (id === null || !confirm('Confirma a inativação desta tabela de preço?')) return;
    this.tabelas.inativar(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.snack.open('Tabela inativada.', 'OK', { duration: 3000 }); void this.router.navigate(['/tabelas-preco']); },
      error: () => this.snack.open('Falha ao inativar.', 'OK', { duration: 4000 }),
    });
  }

  private carregar(id: number): void {
    this.modo.set('edicao');
    this.tabelaId.set(id);
    this.carregando.set(true);
    this.tabelas.obter(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (t) => {
        this.codigo.set(t.codigo); this.descricao.set(t.descricao);
        this.idCategoria.set(t.idCategoria || null);
        this.margemVenda.set(t.margemVenda); this.margemMinima.set(t.margemMinima); this.margemMaxima.set(t.margemMaxima);
        this.itens.set(t.itens ?? []);
        this.carregando.set(false);
      },
      error: () => { this.carregando.set(false); this.snack.open('Tabela não encontrada.', 'OK', { duration: 4000 }); },
    });
  }

  private extrairErros(err: HttpErrorResponse): string[] {
    const corpo = err.error;
    if (corpo?.erros && Array.isArray(corpo.erros)) return corpo.erros;
    if (corpo?.errors && typeof corpo.errors === 'object') return Object.values(corpo.errors as Record<string, string[]>).flat();
    return ['Não foi possível salvar a tabela de preço.'];
  }
}
