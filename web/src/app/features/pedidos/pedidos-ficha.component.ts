import { Component, DestroyRef, ElementRef, computed, effect, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { FormControl, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MatAutocompleteModule, MatAutocompleteSelectedEvent } from '@angular/material/autocomplete';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { CurrencyPipe } from '@angular/common';
import { Subject, debounceTime, distinctUntilChanged, filter, forkJoin, switchMap } from 'rxjs';
import { ItemLookup } from '../../core/models/item-lookup';
import { ProdutoListItem } from '../../core/models/produto';
import { Pedido } from '../../core/models/pedido';
import { AuthService } from '../../core/auth.service';
import { LookupsService } from '../../core/lookups.service';
import { ColRelatorio, imprimirRelatorio } from '../../shared/relatorio-print';
import { ProdutosService } from '../../core/produtos.service';
import { PedidosService } from '../../core/pedidos.service';
import { PedidoConfirmacaoToastComponent } from './pedido-confirmacao-toast.component';
import { SgeFichaComponent } from '../../shared/sge-ficha/sge-ficha.component';
import { FichaConfig } from '../../shared/sge-ficha/sge-ficha.types';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';
import { SgeEnterNextDirective } from '../../shared/sge-ficha/sge-enter-next.directive';
import { SgeDecimalInputDirective } from '../../shared/sge-decimal-input.directive';

/** Linha de item no front (inputs editáveis + info do produto p/ exibição). */
interface LinhaItem {
  idProduto: number;
  codigo: string;
  descricao: string;
  quantidade: number;
  precoUnitario: number;
  desconto: number;
}

/** Linha de vencimento no front (data como yyyy-mm-dd p/ o input type=date). */
interface LinhaVencto {
  parcela: number;
  data: string;
  valor: number;
}

@Component({
  selector: 'app-pedidos-ficha',
  imports: [
    ReactiveFormsModule, FormsModule, RouterLink, CurrencyPipe, SgeFichaComponent, SgePageHeaderComponent,
    MatAutocompleteModule, MatFormFieldModule, MatInputModule, MatIconModule,
    MatButtonModule, MatProgressBarModule, MatTooltipModule, SgeEnterNextDirective, SgeDecimalInputDirective,
  ],
  template: `
    <sge-page-header [titulo]="titulo()" icone="receipt_long">
      <a mat-icon-button [routerLink]="basePath" matTooltip="Voltar"><mat-icon>arrow_back</mat-icon></a>
    </sge-page-header>

    <div class="ped" sgeEnterNext>
      @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }

      @if (config(); as cfg) {
        @if (modelo(); as m) {
          <sge-ficha #fichaHeader [config]="cfg" [modelo]="m" [erros]="erros()" [mostrarAcoes]="false" [somenteLeitura]="!editavel()" />
          @if (!editavel()) {
            <p class="ped__bloqueio"><mat-icon>lock</mat-icon> Pedido {{ statusInfo()?.descricao }} — somente leitura. Apenas pedidos em <b>Aberto</b> podem ser editados.</p>
          }

          <!-- Itens: digitação por teclado (ENTER avança); produto → qtd → preço → desc → ENTER inclui -->
          <section class="ped__itens">
            @if (editavel()) {
            <div class="ped__add">
              <mat-form-field appearance="outline" subscriptSizing="dynamic" class="ped__prod">
                <mat-label>Adicionar produto</mat-label>
                <mat-icon matPrefix>search</mat-icon>
                <input #produtoInput matInput [formControl]="busca" [matAutocomplete]="auto" autocomplete="off" />
                <mat-autocomplete #auto="matAutocomplete" [displayWith]="exibir" (optionSelected)="selecionarProduto($event)">
                  @for (op of opcoes(); track op.id) {
                    <mat-option [value]="op">{{ op.codigo }} — {{ op.descricao }}</mat-option>
                  }
                </mat-autocomplete>
              </mat-form-field>
              <mat-form-field appearance="outline" subscriptSizing="dynamic" class="ped__qtd">
                <mat-label>Qtd</mat-label>
                <input #qtdInput matInput type="text" inputmode="decimal" sgeDecimalInput [formControl]="qtd" />
              </mat-form-field>
              <mat-form-field appearance="outline" subscriptSizing="dynamic" class="ped__qtd">
                <mat-label>Preço</mat-label>
                <input matInput type="text" inputmode="decimal" sgeDecimalInput [formControl]="preco" />
              </mat-form-field>
              <mat-form-field appearance="outline" subscriptSizing="dynamic" class="ped__qtd">
                <mat-label>Desc.</mat-label>
                <input matInput type="text" inputmode="decimal" sgeDecimalInput [formControl]="desc" data-sge-enter-action
                       (keydown.enter)="adicionarTeclado($event)" />
              </mat-form-field>
              <button mat-flat-button class="sge-btn-brand" [disabled]="!produtoSel()" (click)="adicionar()">
                <mat-icon>add</mat-icon> Incluir item
              </button>
            </div>
            }

            <table class="ped__tab">
              <thead><tr>
                <th>Cód</th><th>Produto</th><th>CFOP</th><th class="r">Qtd</th><th class="r">Preço</th><th class="r">Desc</th>
                <th class="r">Total</th><th class="r">ICMS</th><th class="r">ST</th><th class="r">IPI</th>
                <th class="r">PIS</th><th class="r">COFINS</th><th></th>
              </tr></thead>
              <tbody>
                @for (it of itens(); track $index) {
                  <tr>
                    <td>{{ it.codigo }}</td><td>{{ it.descricao }}</td><td>{{ calc($index)?.cfop }}</td>
                    <td class="r"><input class="ped__cel" type="text" inputmode="decimal" sgeDecimalInput [disabled]="!editavel()" [(ngModel)]="it.quantidade" (ngModelChange)="agendarRecalculo()" /></td>
                    <td class="r"><input class="ped__cel" type="text" inputmode="decimal" sgeDecimalInput [disabled]="!editavel()" [(ngModel)]="it.precoUnitario" (ngModelChange)="agendarRecalculo()" /></td>
                    <td class="r"><input class="ped__cel" type="text" inputmode="decimal" sgeDecimalInput [disabled]="!editavel()" [(ngModel)]="it.desconto" (ngModelChange)="agendarRecalculo()" /></td>
                    <td class="r">{{ calc($index)?.totalProduto | currency:'BRL' }}</td>
                    <td class="r">{{ calc($index)?.icmsValor | currency:'BRL' }}</td>
                    <td class="r">{{ calc($index)?.icmsValorSt | currency:'BRL' }}</td>
                    <td class="r">{{ calc($index)?.ipiValor | currency:'BRL' }}</td>
                    <td class="r">{{ calc($index)?.pisValor | currency:'BRL' }}</td>
                    <td class="r">{{ calc($index)?.cofinsValor | currency:'BRL' }}</td>
                    <td class="r">@if (editavel()) { <button mat-icon-button (click)="remover($index)" matTooltip="Remover"><mat-icon>delete</mat-icon></button> }</td>
                  </tr>
                } @empty { <tr><td colspan="13" class="ped__vazio">Nenhum item. Use “Adicionar produto”.</td></tr> }
              </tbody>
            </table>

            @if (calculado(); as c) {
              <div class="ped__tot">
                <span>Produtos: <b>{{ c.totalProduto | currency:'BRL' }}</b></span>
                <span>ICMS: <b>{{ c.icmsValor | currency:'BRL' }}</b></span>
                <span>ICMS-ST: <b>{{ c.icmsValorSt | currency:'BRL' }}</b></span>
                <span>IPI: <b>{{ c.ipiValor | currency:'BRL' }}</b></span>
                <span>PIS: <b>{{ c.pisValor | currency:'BRL' }}</b></span>
                <span>COFINS: <b>{{ c.cofinsValor | currency:'BRL' }}</b></span>
                <span class="ped__total">Total do pedido: <b>{{ c.totalPedido | currency:'BRL' }}</b></span>
              </div>
            }
          </section>

          <!-- Vencimentos (parcelas) -->
          <section class="ped__venc">
            <div class="ped__venc-cab">
              <h3>Vencimentos</h3>
              @if (editavel()) {
                <button mat-stroked-button (click)="gerarParcelas()" matTooltip="Gera parcelas do prazo (ex.: 30,60,90) sobre o total">
                  <mat-icon>event_repeat</mat-icon> Gerar parcelas
                </button>
                <button mat-stroked-button (click)="adicionarVencto()"><mat-icon>add</mat-icon> Parcela</button>
              }
              <span class="ped__venc-soma" [class.ped__venc-dif]="!somaConfere()">
                Soma: {{ somaVenctos() | currency:'BRL' }}{{ somaConfere() ? '' : ' ≠ total' }}
              </span>
            </div>
            <table class="ped__tab">
              <thead><tr><th class="r">Parc.</th><th>Vencimento</th><th class="r">Valor</th><th></th></tr></thead>
              <tbody>
                @for (v of vencimentos(); track $index) {
                  <tr>
                    <td class="r">{{ v.parcela }}</td>
                    <td><input class="ped__cel ped__cel-data" type="date" [disabled]="!editavel()" [(ngModel)]="v.data" /></td>
                    <td class="r"><input class="ped__cel" type="text" inputmode="decimal" sgeDecimalInput [disabled]="!editavel()" [(ngModel)]="v.valor" /></td>
                    <td class="r">@if (editavel()) { <button mat-icon-button (click)="removerVencto($index)" matTooltip="Remover"><mat-icon>delete</mat-icon></button> }</td>
                  </tr>
                } @empty { <tr><td colspan="4" class="ped__vazio">Sem parcelas. Use “Gerar parcelas”.</td></tr> }
              </tbody>
            </table>
          </section>

          <div class="ped__acoes">
            @if (statusInfo(); as st) {
              <span class="ped__status">Status: <b>{{ st.descricao }}</b></span>
            }
            @if (podeSalvar()) {
              <button mat-flat-button class="sge-btn-brand" [disabled]="salvando()" (click)="salvar()">
                <mat-icon>save</mat-icon> Salvar
              </button>
            }
            @if (modo() === 'edicao' && aberto() && auth.podeAlterar(rotina)) {
              <button mat-flat-button color="primary" (click)="confirmar()">
                <mat-icon>check_circle</mat-icon> Confirmar
              </button>
            }
            @if (modo() === 'edicao' && confirmado() && auth.podeAlterar(rotina)) {
              <button mat-stroked-button color="primary" (click)="reabrir()" matTooltip="Volta para Aberto e estorna o financeiro/estoque/nota gerados">
                <mat-icon>lock_open</mat-icon> Voltar para Aberto
              </button>
            }
            <button mat-stroked-button [routerLink]="basePath"><mat-icon>arrow_back</mat-icon> Voltar</button>
            @if (itens().length) {
              <button mat-stroked-button (click)="imprimirPedido()"><mat-icon>print</mat-icon> Imprimir</button>
            }
            @if (modo() === 'edicao' && !faturado() && auth.podeExcluir(rotina)) {
              <button mat-stroked-button color="warn" (click)="cancelar()"><mat-icon>block</mat-icon> Cancelar</button>
            }
          </div>
        }
      }
    </div>
  `,
  styles: [`
    .ped { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .ped__bloqueio { display: flex; align-items: center; gap: .4rem; margin: 0; padding: .5rem .8rem; background: #fff4e5; border: 1px solid #ffd9a0; border-radius: 6px; color: #8a5300; font-size: .85rem; }
    .ped__bloqueio mat-icon { font-size: 18px; width: 18px; height: 18px; }
    .ped__add { display: flex; gap: .5rem; align-items: center; flex-wrap: wrap; }
    .ped__prod { flex: 1 1 320px; } .ped__qtd { width: 110px; }
    .ped__tab { width: 100%; border-collapse: collapse; margin-top: .5rem; }
    .ped__tab th, .ped__tab td { padding: .3rem .5rem; border-bottom: 1px solid #eee; font-size: .9rem; }
    .ped__tab th { color: var(--sge-text-secondary); font-size: .78rem; }
    .ped__tab .r { text-align: right; }
    .ped__cel { width: 72px; text-align: right; border: 1px solid #ccc; border-radius: 4px; padding: 2px 4px; font: inherit; }
    .ped__cel-data { width: 140px; text-align: left; }
    .ped__venc { display: flex; flex-direction: column; gap: .5rem; }
    .ped__venc-cab { display: flex; align-items: center; gap: .75rem; }
    .ped__venc-cab h3 { margin: 0; color: var(--sge-brand); }
    .ped__venc-soma { margin-left: auto; font-size: .9rem; }
    .ped__venc-dif { color: #b71c1c; font-weight: 600; }
    .ped__vazio { text-align: center; color: var(--sge-text-muted); font-style: italic; }
    .ped__tot { display: flex; gap: 1.2rem; align-items: center; flex-wrap: wrap; padding: .75rem 1rem;
                background: var(--sge-brand-soft); border-radius: 8px; }
    .ped__total { margin-left: auto; font-size: 1.05rem; color: var(--sge-brand); }
    .ped__acoes { display: flex; gap: .5rem; flex-wrap: wrap; align-items: center; }
    .ped__status { margin-right: .5rem; color: rgba(0,0,0,.7); }
  `],
})
export class PedidosFichaComponent {
  private readonly pedidos = inject(PedidosService);
  private readonly produtos = inject(ProdutosService);
  private readonly lookups = inject(LookupsService);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snack = inject(MatSnackBar);
  protected readonly auth = inject(AuthService);

  private readonly fichaHeader = viewChild<SgeFichaComponent>('fichaHeader');
  private readonly produtoInput = viewChild<ElementRef<HTMLInputElement>>('produtoInput');
  private readonly qtdInput = viewChild<ElementRef<HTMLInputElement>>('qtdInput');

  /** Dispara o recálculo (preview) no back, debounced — cálculo da nota enquanto digita. */
  private readonly recalc$ = new Subject<void>();

  protected readonly tipo = (this.rota.snapshot.data['tipo'] as string) ?? 'saida';
  protected readonly rotina = this.tipo === 'entrada' ? 53 : 17;
  protected readonly basePath = this.tipo === 'entrada' ? '/pedidos-entrada' : '/pedidos-saida';

  readonly config = signal<FichaConfig | null>(null);
  readonly modelo = signal<Record<string, unknown> | null>(null);
  readonly itens = signal<LinhaItem[]>([]);
  readonly vencimentos = signal<LinhaVencto[]>([]);
  readonly calculado = signal<Pedido | null>(null);
  readonly statusInfo = signal<{ id: number; descricao: string } | null>(null);
  readonly modo = signal<'novo' | 'edicao'>('novo');
  readonly pedidoId = signal<number | null>(null);
  readonly carregando = signal(false);
  readonly salvando = signal(false);
  readonly erros = signal<string[]>([]);

  // Autocomplete de produto + draft do item.
  readonly busca = new FormControl<string | ProdutoListItem>('', { nonNullable: true });
  readonly opcoes = signal<ProdutoListItem[]>([]);
  readonly produtoSel = signal<ProdutoListItem | null>(null);
  readonly qtd = new FormControl(1, { nonNullable: true });
  readonly preco = new FormControl(0, { nonNullable: true });
  readonly desc = new FormControl(0, { nonNullable: true });

  readonly titulo = computed(() => {
    const t = this.tipo === 'entrada' ? 'Pedido de Entrada' : 'Pedido de Saída';
    return this.modo() === 'novo' ? `Novo ${t.toLowerCase()}` : t;
  });

  /** Editável só quando novo ou em status Aberto (fiel ao legado: confirmado/faturado/cancelado travam). */
  editavel(): boolean {
    return this.modo() === 'novo' || this.aberto();
  }

  /** Pedido Faturado (saída 64/68) — não pode ser cancelado. */
  faturado(): boolean {
    const id = this.statusInfo()?.id;
    return id === 64 || id === 68;
  }

  podeSalvar(): boolean {
    if (!this.editavel()) return false;
    return this.modo() === 'novo' ? this.auth.podeIncluir(this.rotina) : this.auth.podeAlterar(this.rotina);
  }

  constructor() {
    forkJoin({
      correntistas: this.lookups.correntistas(),
      vendedores: this.lookups.vendedores(),
      transportadores: this.lookups.transportadores(),
      formas: this.lookups.formasPagamento(),
      formulas: this.lookups.formulasPagamento(),
      naturezas: this.lookups.naturezas(),
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe((lk) => this.config.set(this.montarConfig(lk)));

    this.rota.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((pm) => {
      this.erros.set([]);
      const idStr = pm.get('id');
      if (!idStr) {
        this.modo.set('novo'); this.pedidoId.set(null);
        this.modelo.set({}); this.itens.set([]); this.vencimentos.set([]); this.calculado.set(null);
        this.statusInfo.set(null);
        return;
      }
      this.carregar(Number(idStr));
    });

    // Busca incremental de produtos.
    this.busca.valueChanges.pipe(
      filter((v): v is string => typeof v === 'string'),
      debounceTime(250), distinctUntilChanged(),
      switchMap((termo) => this.produtos.listar({ termo, ordenarPor: 'descricao', descendente: false, pagina: 1, tamanho: 8 })),
      takeUntilDestroyed(this.destroyRef),
    ).subscribe((res) => this.opcoes.set(res.itens));

    // Cálculo da nota enquanto digita (back, debounced) — preview, não grava.
    this.recalc$.pipe(
      debounceTime(300),
      switchMap(() => this.pedidos.calcular(this.montarPayload())),
      takeUntilDestroyed(this.destroyRef),
    ).subscribe((c) => this.calculado.set(c));

    // Campos monetários do cabeçalho (frete/seguro/despesas/desconto) também recalculam.
    effect(() => {
      const ficha = this.fichaHeader();
      if (!ficha) return;
      ficha.form().valueChanges
        .pipe(debounceTime(300), takeUntilDestroyed(this.destroyRef))
        .subscribe(() => { if (this.itens().length) this.agendarRecalculo(); });
    });
  }

  /** Enfileira um recálculo (debounced). Zera os totais quando não há itens. */
  agendarRecalculo(): void {
    if (this.itens().length === 0) { this.calculado.set(null); return; }
    this.recalc$.next();
  }

  /** Impostos calculados da linha (por índice), vindos do preview do back. */
  calc(indice: number) {
    return this.calculado()?.itens?.[indice];
  }

  exibir(v: string | ProdutoListItem): string {
    return typeof v === 'string' || !v ? '' : `${v.codigo} — ${v.descricao}`;
  }

  /** Imprime a ficha do pedido (itens + total) numa página limpa (Ctrl+P → PDF). */
  imprimirPedido(): void {
    const fmt = (n: number) => Number(n || 0).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    const cols: ColRelatorio<LinhaItem>[] = [
      { titulo: 'Código', valor: (i) => i.codigo },
      { titulo: 'Produto', valor: (i) => i.descricao },
      { titulo: 'Qtd', valor: (i) => fmt(i.quantidade), n: true },
      { titulo: 'Preço un.', valor: (i) => fmt(i.precoUnitario), n: true },
      { titulo: 'Desc.', valor: (i) => fmt(i.desconto), n: true },
      { titulo: 'Total', valor: (i) => fmt(i.quantidade * i.precoUnitario - i.desconto), n: true },
    ];
    const total = this.calculado()?.totalPedido ?? this.itens().reduce((s, i) => s + i.quantidade * i.precoUnitario - i.desconto, 0);
    imprimirRelatorio('Ficha de Pedido', `${this.itens().length} item(ns) — Total: R$ ${fmt(total)}`, cols, this.itens());
  }

  selecionarProduto(ev: MatAutocompleteSelectedEvent): void {
    const p = ev.option.value as ProdutoListItem;
    this.produtoSel.set(p);
    this.preco.setValue(p.precoVenda ?? 0); // preço base (fallback)
    // Preço pela tabela do correntista (fallback no base) — fiel ao clsPedido:2573.
    const idCorrentista = Number(this.fichaHeader()?.form().getRawValue()?.['idCorrentista']) || 0;
    if (idCorrentista > 0) {
      this.lookups.precoProduto(p.id, idCorrentista)
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe((r) => { if (r?.preco > 0) this.preco.setValue(r.preco); });
    }
    // Fluxo de teclado: foca a quantidade para o operador seguir com ENTER.
    setTimeout(() => this.qtdInput()?.nativeElement.focus(), 0);
  }

  /** Foca um input da linha de item (encadeamento por ENTER: qtd→preço→desc). */
  focar(el: HTMLInputElement): void {
    el.focus();
    el.select();
  }

  /** ENTER no campo Desconto: inclui o item e volta o foco ao Produto (loop de digitação). */
  adicionarTeclado(ev: Event): void {
    ev.preventDefault();
    ev.stopPropagation();
    this.adicionar();
  }

  adicionar(): void {
    const p = this.produtoSel();
    if (!p) return;
    this.itens.update((arr) => [...arr, {
      idProduto: p.id, codigo: p.codigo, descricao: p.descricao,
      quantidade: Number(this.qtd.value) || 0,
      precoUnitario: Number(this.preco.value) || 0, desconto: Number(this.desc.value) || 0,
    }]);
    this.produtoSel.set(null);
    this.busca.setValue('', { emitEvent: false });
    this.qtd.setValue(1); this.preco.setValue(0); this.desc.setValue(0);
    this.agendarRecalculo();
    setTimeout(() => this.produtoInput()?.nativeElement.focus(), 0);
  }

  remover(indice: number): void {
    this.itens.update((arr) => arr.filter((_, i) => i !== indice));
    this.agendarRecalculo();
  }

  // --- Vencimentos (parcelas) ---
  /** Gera parcelas a partir do PrazoPagto (ex.: "30,60,90"; "A Vista"=0) sobre o total do pedido. */
  gerarParcelas(): void {
    const prazo = String(this.fichaHeader()?.form().getRawValue()?.['prazoPagto'] ?? '').trim();
    const total = this.calculado()?.totalPedido ?? 0;
    if (total <= 0) { this.snack.open('Inclua itens antes de gerar as parcelas.', 'OK', { duration: 3000 }); return; }

    // Dias: números separados por vírgula; sem números (ex.: "A Vista" ou vazio) = 1 parcela à vista.
    const dias = prazo.split(/[,;/]/).map((d) => parseInt(d.trim(), 10)).filter((n) => !isNaN(n));
    const lista = dias.length ? dias : [0];
    const n = lista.length;
    const base = Math.floor((total / n) * 100) / 100;
    const hoje = new Date(); hoje.setHours(0, 0, 0, 0);

    const venctos: LinhaVencto[] = lista.map((d, i) => {
      const data = new Date(hoje); data.setDate(data.getDate() + d);
      const valor = i === n - 1 ? Math.round((total - base * (n - 1)) * 100) / 100 : base; // última ajusta o resto
      return { parcela: i + 1, data: this.dataParaStr(data), valor };
    });
    this.vencimentos.set(venctos);
  }

  adicionarVencto(): void {
    this.vencimentos.update((arr) => [...arr, { parcela: arr.length + 1, data: this.dataParaStr(new Date()), valor: 0 }]);
  }

  removerVencto(indice: number): void {
    this.vencimentos.update((arr) => arr.filter((_, i) => i !== indice).map((v, i) => ({ ...v, parcela: i + 1 })));
  }

  somaVenctos(): number {
    return this.vencimentos().reduce((s, v) => s + (Number(v.valor) || 0), 0);
  }

  somaConfere(): boolean {
    const total = this.calculado()?.totalPedido ?? 0;
    if (this.vencimentos().length === 0) return true;
    return Math.abs(this.somaVenctos() - total) < 0.01;
  }

  private dataParaStr(d: Date): string {
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
  }

  private dataParaUnix(s: string): number {
    if (!s) return 0;
    return Math.floor(new Date(s + 'T00:00:00').getTime() / 1000);
  }

  private unixParaStr(seg: number): string {
    return seg > 0 ? this.dataParaStr(new Date(seg * 1000)) : '';
  }

  salvar(): void {
    this.erros.set([]);
    this.salvando.set(true);
    const req = this.modo() === 'novo'
      ? this.pedidos.criar(this.montarPayload())
      : this.pedidos.atualizar(this.pedidoId()!, this.montarPayload());
    req.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (p) => {
        this.salvando.set(false);
        this.snack.open('Pedido salvo.', 'OK', { duration: 3000 });
        if (this.modo() === 'novo') void this.router.navigate([this.basePath, p.id]);
        else this.carregar(p.id);
      },
      error: (err: HttpErrorResponse) => { this.salvando.set(false); this.erros.set(this.extrairErros(err)); },
    });
  }

  /** Pedido em status Aberto (saída 62 / entrada 111) — habilita Confirmar. */
  aberto(): boolean {
    const id = this.statusInfo()?.id;
    return id === 62 || id === 111;
  }

  /** Pedido Confirmado (saída 63 / entrada 112) — habilita "Voltar para Aberto". */
  confirmado(): boolean {
    const id = this.statusInfo()?.id;
    return id === 63 || id === 112;
  }

  confirmar(): void {
    const id = this.pedidoId();
    if (id === null || !confirm('Confirmar o pedido? Isso gera a conta a receber/pagar.')) return;
    this.pedidos.confirmar(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.snack.open('Pedido confirmado — conta gerada.', 'OK', { duration: 4000 }); this.carregar(id); },
      error: (err: HttpErrorResponse) => {
        const erros = this.extrairErros(err);
        if (erros[0]?.startsWith('Estoque insuficiente')) {
          this.erros.set([]);
          this.snack.openFromComponent(PedidoConfirmacaoToastComponent, {
            data: {
              titulo: 'Estoque insuficiente',
              resumo: `O pedido #${id} não foi confirmado. Confira os produtos e saldos:`,
              falhas: [{ pedidoId: id, mensagens: erros.slice(1) }],
            },
            duration: 15000,
            horizontalPosition: 'center',
            panelClass: 'pedido-confirmacao-toast-panel',
            verticalPosition: 'top',
          });
        } else {
          this.erros.set(erros);
          this.snack.open(erros[0] ?? 'Falha ao confirmar.', 'OK', { duration: 6000 });
        }
      },
    });
  }

  reabrir(): void {
    const id = this.pedidoId();
    if (id === null || !confirm('Voltar o pedido para Aberto? Isso ESTORNA o financeiro, o estoque e exclui a nota gerados na confirmação.')) return;
    this.pedidos.reabrir(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.snack.open('Pedido reaberto — efeitos estornados.', 'OK', { duration: 4000 }); this.carregar(id); },
      error: (err: HttpErrorResponse) => this.snack.open(this.extrairErros(err)[0] ?? 'Falha ao reabrir.', 'OK', { duration: 4000 }),
    });
  }

  cancelar(): void {
    const id = this.pedidoId();
    if (id === null || !confirm('Confirma o cancelamento deste pedido?')) return;
    this.pedidos.cancelar(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.snack.open('Pedido cancelado.', 'OK', { duration: 3000 }); void this.router.navigate([this.basePath]); },
      error: () => this.snack.open('Falha ao cancelar.', 'OK', { duration: 4000 }),
    });
  }

  private montarPayload(): Record<string, unknown> {
    const h = this.fichaHeader()?.form().getRawValue() ?? {};
    const vencimentos = this.vencimentos().map((v) => ({
      parcela: v.parcela, dataVencto: this.dataParaUnix(v.data), valor: Number(v.valor) || 0,
    }));
    return { ...h, tipo: this.tipo, itens: this.itens(), vencimentos };
  }

  private carregar(id: number): void {
    this.modo.set('edicao'); this.pedidoId.set(id); this.carregando.set(true); this.modelo.set(null);
    this.pedidos.obter(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (p) => {
        const { itens, ...header } = p;
        this.modelo.set(header as unknown as Record<string, unknown>);
        this.itens.set(itens.map((i) => ({
          idProduto: i.idProduto, codigo: i.codigo, descricao: i.descricao,
          quantidade: i.quantidade, precoUnitario: i.precoUnitario, desconto: i.desconto,
        })));
        this.vencimentos.set((p.vencimentos ?? []).map((v) => ({
          parcela: v.parcela, data: this.unixParaStr(v.dataVencto), valor: v.valor,
        })));
        this.calculado.set(p);
        this.statusInfo.set({ id: p.idStatus, descricao: p.statusDescricao });
        this.carregando.set(false);
      },
      error: () => { this.carregando.set(false); this.snack.open('Pedido não encontrado.', 'OK', { duration: 4000 }); },
    });
  }

  private extrairErros(err: HttpErrorResponse): string[] {
    const c = err.error;
    if (c?.erros && Array.isArray(c.erros)) return c.erros;
    if (c?.errors && typeof c.errors === 'object') return Object.values(c.errors as Record<string, string[]>).flat();
    return ['Não foi possível salvar o pedido.'];
  }

  private montarConfig(lk: {
    correntistas: ItemLookup[]; vendedores: ItemLookup[]; transportadores: ItemLookup[];
    formas: ItemLookup[]; formulas: ItemLookup[]; naturezas: ItemLookup[];
  }): FichaConfig {
    return {
      titulo: 'Pedido',
      campos: [
        { campo: 'idCorrentista', rotulo: 'Correntista', tipo: 'select', opcoes: lk.correntistas, largura: 3 },
        { campo: 'idNatureza1', rotulo: 'Natureza 1 (CFOP — tributado)', tipo: 'select', opcoes: lk.naturezas, largura: 3 },
        { campo: 'idNatureza2', rotulo: 'Natureza 2 (CFOP2 — isento, opcional)', tipo: 'select', opcoes: lk.naturezas, largura: 3 },
        { campo: 'idVendedor', rotulo: 'Vendedor', tipo: 'select', opcoes: lk.vendedores, largura: 2 },
        { campo: 'idTransportador', rotulo: 'Transportador', tipo: 'select', opcoes: lk.transportadores, largura: 2 },
        { campo: 'idFormaPagto', rotulo: 'Forma de pagamento', tipo: 'select', opcoes: lk.formas, largura: 2 },
        { campo: 'idFormulaPagto', rotulo: 'Fórmula de pagamento', tipo: 'select', opcoes: lk.formulas, largura: 2 },
        { campo: 'prazoPagto', rotulo: 'Prazo' },
        { campo: 'frete', rotulo: 'Frete', tipo: 'moeda' },
        { campo: 'seguro', rotulo: 'Seguro', tipo: 'moeda' },
        { campo: 'despesas', rotulo: 'Despesas', tipo: 'moeda' },
        { campo: 'desconto', rotulo: 'Desconto', tipo: 'moeda' },
        { campo: 'observacao', rotulo: 'Observação', tipo: 'textarea', largura: 4 },
      ],
    };
  }
}
