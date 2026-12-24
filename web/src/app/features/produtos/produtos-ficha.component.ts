import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { MatAutocompleteModule, MatAutocompleteSelectedEvent } from '@angular/material/autocomplete';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { debounceTime, distinctUntilChanged, filter, forkJoin, map, switchMap } from 'rxjs';
import { ItemLookup } from '../../core/models/item-lookup';
import { ProdutoListItem } from '../../core/models/produto';
import { AuthService } from '../../core/auth.service';
import { LookupsService } from '../../core/lookups.service';
import { ProdutosService } from '../../core/produtos.service';
import { SgeFichaComponent } from '../../shared/sge-ficha/sge-ficha.component';
import { FichaConfig } from '../../shared/sge-ficha/sge-ficha.types';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';

/**
 * Ficha de Produto (criar/editar/inativar). Carrega os lookups (combos de FK, incl. o
 * autocomplete de fornecedor → correntistas) e monta o &lt;sge-ficha&gt; genérico editável.
 * O autocomplete do topo navega entre produtos (substituto do TrueDBCombo do SGe).
 */
@Component({
  selector: 'app-produtos-ficha',
  imports: [
    ReactiveFormsModule, RouterLink, SgeFichaComponent, SgePageHeaderComponent,
    MatAutocompleteModule, MatFormFieldModule, MatInputModule,
    MatIconModule, MatButtonModule, MatProgressBarModule, MatTooltipModule,
  ],
  template: `
    <sge-page-header [titulo]="modo() === 'novo' ? 'Novo produto' : 'Produto'" icone="inventory_2">
      <a mat-icon-button routerLink="/produtos" aria-label="Voltar à lista" matTooltip="Voltar">
        <mat-icon>arrow_back</mat-icon>
      </a>
    </sge-page-header>

    <div class="ficha-page">
      <mat-form-field appearance="outline" subscriptSizing="dynamic" class="ficha-page__localizar">
        <mat-label>Localizar produto</mat-label>
        <mat-icon matPrefix>search</mat-icon>
        <input matInput [formControl]="localizar" [matAutocomplete]="auto" autocomplete="off" />
        <mat-autocomplete #auto="matAutocomplete" [displayWith]="exibir" (optionSelected)="abrir($event)">
          @for (op of opcoes(); track op.id) {
            <mat-option [value]="op">{{ op.codigo }} — {{ op.descricao }}</mat-option>
          }
        </mat-autocomplete>
      </mat-form-field>

      @if (carregando()) {
        <mat-progress-bar mode="indeterminate" />
      }

      @if (config(); as cfg) {
        @if (modelo(); as m) {
          <sge-ficha [config]="cfg" [modelo]="m" [erros]="erros()" [salvando]="salvando()"
                     [podeSalvar]="podeSalvar()" (salvar)="onSalvar($event)">
            <button acoes mat-stroked-button routerLink="/produtos">
              <mat-icon>arrow_back</mat-icon> Voltar à lista
            </button>
            @if (auth.podeIncluir(rotina)) {
              <button acoes mat-stroked-button (click)="novo()">
                <mat-icon>add</mat-icon> Novo
              </button>
            }
            @if (modo() === 'edicao' && auth.podeExcluir(rotina)) {
              <button acoes mat-stroked-button color="warn" (click)="inativar()">
                <mat-icon>block</mat-icon> Inativar
              </button>
            }
          </sge-ficha>
        }
      }
    </div>
  `,
  styles: [`
    .ficha-page { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .ficha-page__localizar { width: min(420px, 100%); }
  `],
})
export class ProdutosFichaComponent {
  private readonly produtos = inject(ProdutosService);
  private readonly lookups = inject(LookupsService);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snack = inject(MatSnackBar);
  protected readonly auth = inject(AuthService);

  /** idRotina de Produtos (_cad_rotinas) — base do gating dos botões. */
  protected readonly rotina = 12;

  /** Salvar = Incluir (novo) / Alterar (edição). */
  podeSalvar(): boolean {
    return this.modo() === 'novo' ? this.auth.podeIncluir(this.rotina) : this.auth.podeAlterar(this.rotina);
  }

  readonly localizar = new FormControl<string | ProdutoListItem>('', { nonNullable: true });
  readonly opcoes = signal<ProdutoListItem[]>([]);

  readonly config = signal<FichaConfig | null>(null);
  readonly modelo = signal<Record<string, unknown> | null>(null);
  readonly modo = signal<'novo' | 'edicao'>('novo');
  readonly produtoId = signal<number | null>(null);
  readonly carregando = signal(false);
  readonly salvando = signal(false);
  readonly erros = signal<string[]>([]);

  constructor() {
    // 1) Lookups dos combos (uma vez) → monta a config da ficha.
    forkJoin({
      status: this.lookups.status(),
      categorias: this.lookups.categorias(),
      unidades: this.lookups.unidades(),
      sittrib: this.lookups.situacoesTributarias(),
      fornecedores: this.lookups.fornecedores(),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((lk) => this.config.set(this.montarConfig(lk)));

    // 2) Rota: /produtos/novo (sem id) ou /produtos/:id.
    this.rota.paramMap
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((pm) => {
        this.erros.set([]);
        const idStr = pm.get('id');
        if (!idStr) {
          this.modo.set('novo');
          this.produtoId.set(null);
          this.modelo.set({ idStatus: 73 });
          return;
        }
        this.carregarProduto(Number(idStr));
      });

    // 3) Autocomplete de navegação entre produtos.
    this.localizar.valueChanges
      .pipe(
        filter((v): v is string => typeof v === 'string'),
        debounceTime(250),
        distinctUntilChanged(),
        switchMap((termo) =>
          this.produtos.listar({ termo, ordenarPor: 'descricao', descendente: false, pagina: 1, tamanho: 8 }),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((res) => this.opcoes.set(res.itens));
  }

  onSalvar(valores: Record<string, unknown>): void {
    this.erros.set([]);
    this.salvando.set(true);
    const requisicao = this.modo() === 'novo'
      ? this.produtos.criar(valores)
      : this.produtos.atualizar(this.produtoId()!, valores);

    requisicao.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (p) => {
        this.salvando.set(false);
        this.snack.open('Produto salvo com sucesso.', 'OK', { duration: 3000 });
        if (this.modo() === 'novo') {
          void this.router.navigate(['/produtos', p.id]);
        } else {
          this.carregarProduto(p.id);
        }
      },
      error: (err: HttpErrorResponse) => {
        this.salvando.set(false);
        this.erros.set(this.extrairErros(err));
      },
    });
  }

  novo(): void {
    void this.router.navigate(['/produtos', 'novo']);
  }

  inativar(): void {
    const id = this.produtoId();
    if (id === null || !confirm('Confirma a inativação deste produto?')) return;
    this.produtos.inativar(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.snack.open('Produto inativado.', 'OK', { duration: 3000 });
        void this.router.navigate(['/produtos']);
      },
      error: () => this.snack.open('Falha ao inativar.', 'OK', { duration: 4000 }),
    });
  }

  exibir(valor: string | ProdutoListItem): string {
    return typeof valor === 'string' || !valor ? '' : `${valor.codigo} — ${valor.descricao}`;
  }

  abrir(evento: MatAutocompleteSelectedEvent): void {
    const item = evento.option.value as ProdutoListItem;
    this.localizar.setValue('', { emitEvent: false });
    this.opcoes.set([]);
    void this.router.navigate(['/produtos', item.id]);
  }

  private carregarProduto(id: number): void {
    this.modo.set('edicao');
    this.produtoId.set(id);
    this.carregando.set(true);
    this.modelo.set(null);
    this.produtos.obter(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (p) => {
        this.modelo.set(p as unknown as Record<string, unknown>);
        this.carregando.set(false);
      },
      error: () => {
        this.carregando.set(false);
        this.snack.open('Produto não encontrado.', 'OK', { duration: 4000 });
      },
    });
  }

  private extrairErros(err: HttpErrorResponse): string[] {
    const corpo = err.error;
    if (corpo?.erros && Array.isArray(corpo.erros)) return corpo.erros;
    if (corpo?.errors && typeof corpo.errors === 'object') {
      return Object.values(corpo.errors as Record<string, string[]>).flat();
    }
    return ['Não foi possível salvar o produto.'];
  }

  private montarConfig(lk: {
    status: ItemLookup[]; categorias: ItemLookup[]; unidades: ItemLookup[];
    sittrib: ItemLookup[]; fornecedores: ItemLookup[];
  }): FichaConfig {
    return {
      titulo: 'Produto',
      campos: [
        { campo: 'codigo', rotulo: 'Código (auto se vazio)' },
        { campo: 'idStatus', rotulo: 'Status', tipo: 'select', opcoes: lk.status },
        {campo: 'ehProdutoAcabado', rotulo: 'Produto acabado', tipo: 'booleano', largura: 1 },
        {campo: 'ehMateriaPrima', rotulo: 'Matéria-prima', tipo: 'booleano', largura: 1 },
        { campo: 'descricaoEstoque', rotulo: 'Descrição (estoque)', largura: 4 },
        { campo: 'descricaoNotaFiscal', rotulo: 'Descrição (nota fiscal)', largura: 4 },
        { campo: 'codigoBarras', rotulo: 'Cód. barras' },
        { campo: 'ncm', rotulo: 'NCM' },
        { campo: 'codigoFiscal', rotulo: 'Cód. fiscal' },
        { campo: 'idCategoria', rotulo: 'Categoria', tipo: 'select', opcoes: lk.categorias },
        { campo: 'idSituacaoTributaria', rotulo: 'Situação tributária', tipo: 'select', opcoes: lk.sittrib, largura: 2 },
        { campo: 'idFornecedor', rotulo: 'Fornecedor', tipo: 'select', opcoes: lk.fornecedores, largura: 2 },
        { campo: 'idUnidadeVolume', rotulo: 'Unidade (volume)', tipo: 'select', opcoes: lk.unidades },
        { campo: 'idUnidadeEmbalagem', rotulo: 'Unidade (embalagem)', tipo: 'select', opcoes: lk.unidades },
        { campo: 'precoCusto', rotulo: 'Preço custo', tipo: 'moeda' },
        { campo: 'custoMedio', rotulo: 'Custo médio', tipo: 'moeda' },
        { campo: 'precoVenda', rotulo: 'Preço venda', tipo: 'moeda' },
        { campo: 'margem', rotulo: 'Margem %', tipo: 'numero' },
        { campo: 'precoMinimo', rotulo: 'Preço mínimo', tipo: 'moeda' },
        { campo: 'precoMaximo', rotulo: 'Preço máximo', tipo: 'moeda' },
        { campo: 'quantidadeEstoque', rotulo: 'Estoque (saldo)', tipo: 'numero', somenteLeitura: true },
        { campo: 'estoqueMinimo', rotulo: 'Estoque mín.', tipo: 'numero' },
        { campo: 'estoqueMaximo', rotulo: 'Estoque máx.', tipo: 'numero' },
        { campo: 'icmsAliquota', rotulo: 'ICMS alíq. %', tipo: 'numero' },
        { campo: 'icmsIncidencia', rotulo: 'ICMS incid. %', tipo: 'numero' },
        { campo: 'ipiAliquota', rotulo: 'IPI alíq. %', tipo: 'numero' },
        { campo: 'ipiIncidencia', rotulo: 'IPI incid. %', tipo: 'numero' },
        { campo: 'margemValorAgregado', rotulo: 'MVA %', tipo: 'numero' },
        { campo: 'aliquotaIcmsSt', rotulo: 'ICMS-ST alíq. %', tipo: 'numero' },
        { campo: 'percentualReducaoSt', rotulo: 'Redução ST %', tipo: 'numero' },
      ],
    };
  }
}
