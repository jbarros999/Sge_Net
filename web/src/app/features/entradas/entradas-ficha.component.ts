import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { SgeSelectBuscaComponent } from '../../shared/sge-select-busca/sge-select-busca.component';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ItemLookup } from '../../core/models/item-lookup';
import { EntradaDetalhe, EntradasService } from '../../core/entradas.service';
import { AuthService } from '../../core/auth.service';
import { LookupsService } from '../../core/lookups.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';
import { SgeEnterNextDirective } from '../../shared/sge-ficha/sge-enter-next.directive';
import { SgeDecimalInputDirective } from '../../shared/sge-decimal-input.directive';

interface LinhaItem { idProduto: number; idUnidade: number; quantidade: number; precoUnitario: number; desconto: number; icmsAliquota: number; }
interface LinhaVencto { parcela: number; dataVencto: string; valor: number; }

/**
 * Ficha de NF de Fornecedor (arq_entradas) — header + itens + vencimentos. O Confirmar dá ENTRADA no
 * estoque (custo médio). Após confirmada (DataFaturamento>0) a NF trava p/ edição (só cancelar estorna).
 */
@Component({
  selector: 'app-entradas-ficha',
  imports: [
    RouterLink, FormsModule, DecimalPipe, SgePageHeaderComponent, SgeEnterNextDirective,
    MatButtonModule, MatIconModule, MatProgressBarModule, MatTooltipModule, MatFormFieldModule, SgeSelectBuscaComponent, MatInputModule,
    SgeDecimalInputDirective,
  ],
  template: `
    <sge-page-header [titulo]="modo() === 'novo' ? 'Nova NF de fornecedor' : ('NF de fornecedor ' + (entradaId() ?? ''))" icone="local_shipping">
      <a mat-icon-button routerLink="/entradas" matTooltip="Voltar"><mat-icon>arrow_back</mat-icon></a>
    </sge-page-header>

    <div class="ficha-page" sgeEnterNext>
      @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }
      @if (erros().length) { <div class="erros">@for (e of erros(); track e) { <p>{{ e }}</p> }</div> }
      @if (confirmada()) {
        <p class="bloqueio"><mat-icon>lock</mat-icon> NF confirmada (entrada no estoque feita) — somente leitura. Cancele para estornar.</p>
      }

      <section class="cab">
        <sge-select-busca class="c-forn" rotulo="Fornecedor" [opcoes]="fornecedores()" [(ngModel)]="idFornecedor" [disabled]="!editavel()" />
        <sge-select-busca class="c-nat" rotulo="Natureza" [opcoes]="naturezas()" [(ngModel)]="idNatureza" [disabled]="!editavel()" />
        <mat-form-field appearance="outline" class="c-sm"><mat-label>Documento (nº)</mat-label>
          <input matInput type="number" [(ngModel)]="docto" [disabled]="!editavel()" /></mat-form-field>
        <mat-form-field appearance="outline" class="c-data"><mat-label>Data</mat-label>
          <input matInput type="date" [(ngModel)]="dataPedido" [disabled]="!editavel()" /></mat-form-field>
        <mat-form-field appearance="outline" class="c-sm"><mat-label>Prazo</mat-label>
          <input matInput [(ngModel)]="prazoPagto" [disabled]="!editavel()" /></mat-form-field>
        <mat-form-field appearance="outline" class="c-sm"><mat-label>Frete</mat-label>
          <input matInput type="text" inputmode="decimal" sgeDecimalInput [(ngModel)]="frete" [disabled]="!editavel()" /></mat-form-field>
        <mat-form-field appearance="outline" class="c-sm"><mat-label>Seguro</mat-label>
          <input matInput type="text" inputmode="decimal" sgeDecimalInput [(ngModel)]="seguro" [disabled]="!editavel()" /></mat-form-field>
        <mat-form-field appearance="outline" class="c-sm"><mat-label>Despesas</mat-label>
          <input matInput type="text" inputmode="decimal" sgeDecimalInput [(ngModel)]="despesas" [disabled]="!editavel()" /></mat-form-field>
        <mat-form-field appearance="outline" class="c-sm"><mat-label>Desconto</mat-label>
          <input matInput type="text" inputmode="decimal" sgeDecimalInput [(ngModel)]="desconto" [disabled]="!editavel()" /></mat-form-field>
        <mat-form-field appearance="outline" class="c-sm"><mat-label>IPI</mat-label>
          <input matInput type="text" inputmode="decimal" sgeDecimalInput [(ngModel)]="ipiValor" [disabled]="!editavel()" /></mat-form-field>
        <mat-form-field appearance="outline" class="c-obs"><mat-label>Observação</mat-label>
          <input matInput [(ngModel)]="observacao" [disabled]="!editavel()" /></mat-form-field>
      </section>

      <section class="bloco">
        <div class="bloco__cab">
          <h3>Itens</h3>
          @if (editavel()) { <button mat-stroked-button class="sge-btn-brand-contrast" (click)="addItem()"><mat-icon>add</mat-icon> Item</button> }
        </div>
        @if (itens().length) {
          <table class="grade">
            <thead><tr><th>Produto</th><th>Un</th><th class="n">Qtde</th><th class="n">Preço</th><th class="n">Desc</th><th class="n">ICMS %</th><th class="n">Total</th><th class="a"></th></tr></thead>
            <tbody>
              @for (it of itens(); track $index; let i = $index) {
                <tr>
                  <td class="prod">
                    <sge-select-busca [compacto]="true"
                                      placeholder="— produto —"
                                      [opcoes]="produtos()"
                                      [ngModel]="it.idProduto"
                                      (ngModelChange)="setItem(i,'idProduto',$event)"
                                      [disabled]="!editavel()" />
                  </td>
                  <td class="un">
                    <sge-select-busca [compacto]="true"
                                      placeholder="—"
                                      [opcoes]="unidades()"
                                      [ngModel]="it.idUnidade"
                                      (ngModelChange)="setItem(i,'idUnidade',$event)"
                                      [disabled]="!editavel()" />
                  </td>
                  <td class="n"><input class="cel" type="text" inputmode="decimal" sgeDecimalInput [ngModel]="it.quantidade" (ngModelChange)="setItem(i,'quantidade',$event)" [disabled]="!editavel()" /></td>
                  <td class="n"><input class="cel" type="text" inputmode="decimal" sgeDecimalInput [ngModel]="it.precoUnitario" (ngModelChange)="setItem(i,'precoUnitario',$event)" [disabled]="!editavel()" /></td>
                  <td class="n"><input class="cel" type="text" inputmode="decimal" sgeDecimalInput [ngModel]="it.desconto" (ngModelChange)="setItem(i,'desconto',$event)" [disabled]="!editavel()" /></td>
                  <td class="n"><input class="cel" type="text" inputmode="decimal" sgeDecimalInput [ngModel]="it.icmsAliquota" (ngModelChange)="setItem(i,'icmsAliquota',$event)" [disabled]="!editavel()" /></td>
                  <td class="n total">{{ totalItem(it) | number:'1.2-2' }}</td>
                  <td class="a">@if (editavel()) { <button mat-icon-button matTooltip="Remover" (click)="remItem(i)"><mat-icon>delete</mat-icon></button> }</td>
                </tr>
              }
            </tbody>
            <tfoot><tr><td colspan="6">Total produtos</td><td class="n total">{{ totalProdutos() | number:'1.2-2' }}</td><td></td></tr></tfoot>
          </table>
        } @else { <p class="vazio">Nenhum item.</p> }
        <p class="totped">Total da NF: <b>{{ totalNf() | number:'1.2-2' }}</b> <span class="hint">(produtos + frete + seguro + despesas − desconto + IPI)</span></p>
      </section>

      <section class="bloco">
        <div class="bloco__cab">
          <h3>Vencimentos</h3>
          @if (editavel()) { <button mat-stroked-button (click)="addVencto()"><mat-icon>add</mat-icon> Parcela</button> }
        </div>
        @if (vencimentos().length) {
          <table class="grade">
            <thead><tr><th class="n">Parc.</th><th>Vencimento</th><th class="n">Valor</th><th class="a"></th></tr></thead>
            <tbody>
              @for (v of vencimentos(); track $index; let i = $index) {
                <tr>
                  <td class="n">{{ v.parcela }}</td>
                  <td><input class="cel cel--data" type="date" [ngModel]="v.dataVencto" (ngModelChange)="setVencto(i,'dataVencto',$event)" [disabled]="!editavel()" /></td>
                  <td class="n"><input class="cel" type="text" inputmode="decimal" sgeDecimalInput [ngModel]="v.valor" (ngModelChange)="setVencto(i,'valor',$event)" [disabled]="!editavel()" /></td>
                  <td class="a">@if (editavel()) { <button mat-icon-button matTooltip="Remover" (click)="remVencto(i)"><mat-icon>delete</mat-icon></button> }</td>
                </tr>
              }
            </tbody>
          </table>
        } @else { <p class="vazio">Sem parcelas.</p> }
      </section>

      <div class="ficha-page__acoes">
        @if (editavel() && auth.podeAlterar(rotina)) {
          <button mat-flat-button class="sge-btn-brand" [disabled]="salvando()" (click)="salvar()"><mat-icon>save</mat-icon> Salvar</button>
        }
        @if (modo() === 'edicao' && !confirmada() && auth.podeAlterar(rotina)) {
          <button mat-flat-button color="primary" (click)="confirmar()"><mat-icon>check_circle</mat-icon> Confirmar (entrada estoque)</button>
        }
        <button mat-stroked-button routerLink="/entradas"><mat-icon>arrow_back</mat-icon> Voltar</button>
        @if (modo() === 'edicao' && auth.podeExcluir(rotina)) {
          <button mat-stroked-button color="warn" (click)="cancelar()"><mat-icon>block</mat-icon> Cancelar</button>
        }
      </div>
    </div>
  `,
  styles: [`
    .ficha-page { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .ficha-page__acoes { display: flex; gap: .5rem; flex-wrap: wrap; }
    .erros { background: #fdecea; border: 1px solid #f5c6cb; border-radius: var(--sge-radius-sm); padding: .5rem 1rem; color: #842029; }
    .bloqueio { display: flex; align-items: center; gap: .4rem; margin: 0; padding: .5rem .8rem; background: #fff4e5; border: 1px solid #ffd9a0; border-radius: 6px; color: #8a5300; font-size: .85rem; }
    .bloqueio mat-icon { font-size: 18px; width: 18px; height: 18px; }
    .cab { display: flex; flex-wrap: wrap; gap: .25rem .75rem; align-items: start; }
    .c-forn { flex: 1 1 260px; } .c-nat { flex: 1 1 220px; } .c-sm { width: 110px; } .c-data { width: 150px; } .c-obs { flex: 1 1 240px; }
    .cab mat-form-field { margin: 0; }
    .bloco__cab { display: flex; align-items: center; justify-content: space-between; margin-bottom: .25rem; }
    .bloco__cab h3 { margin: 0; color: var(--sge-brand); }
    .grade { width: 100%; border-collapse: collapse; font-size: .85rem; }
    .grade th, .grade td { text-align: left; padding: .15rem .4rem; border-bottom: 1px solid var(--sge-border-subtle); vertical-align: middle; }
    .grade th { font-size: .75rem; color: var(--sge-text-secondary); font-weight: 600; background: var(--sge-table-head); }
    .grade th.n, .grade td.n { text-align: right; } .grade th.a, .grade td.a { width: 44px; text-align: center; }
    .grade td.prod { min-width: 220px; } .grade td.un { width: 120px; } .grade td.n { width: 88px; } .grade td.total { font-weight: 600; }
    .grade tbody tr:nth-child(even) { background: var(--sge-zebra); } .grade tfoot td { font-weight: 600; border-top: 2px solid var(--sge-border); }
    .cel { width: 80px; text-align: right; border: 1px solid #cfd2e0; border-radius: 4px; padding: 2px 5px; font: inherit; }
    .cel--data { width: 130px; text-align: left; }
    .celsel { width: 100%; border: 1px solid #cfd2e0; border-radius: 4px; padding: 2px 4px; font: inherit; background: #fff; } .celsel--un { width: 80px; }
    .cel:focus, .celsel:focus { outline: 2px solid var(--sge-brand); outline-offset: -1px; }
    .grade .a button.mat-mdc-icon-button { width: 30px; height: 30px; padding: 3px; }
    .totped { margin: .25rem 0 0; } .totped b { color: var(--sge-brand); }
    .hint { color: var(--sge-text-muted); font-size: .8rem; } .vazio { color: var(--sge-text-muted); font-style: italic; }
  `],
})
export class EntradasFichaComponent {
  private readonly entradas = inject(EntradasService);
  private readonly lookups = inject(LookupsService);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snack = inject(MatSnackBar);
  protected readonly auth = inject(AuthService);
  protected readonly rotina = 132;

  readonly fornecedores = signal<ItemLookup[]>([]);
  readonly naturezas = signal<ItemLookup[]>([]);
  readonly produtos = signal<ItemLookup[]>([]);
  readonly unidades = signal<ItemLookup[]>([]);

  readonly idFornecedor = signal<number | null>(null);
  readonly idNatureza = signal<number | null>(null);
  readonly docto = signal(0);
  readonly dataPedido = signal('');
  readonly prazoPagto = signal('');
  readonly frete = signal(0);
  readonly seguro = signal(0);
  readonly despesas = signal(0);
  readonly desconto = signal(0);
  readonly ipiValor = signal(0);
  readonly observacao = signal('');
  readonly itens = signal<LinhaItem[]>([]);
  readonly vencimentos = signal<LinhaVencto[]>([]);

  readonly modo = signal<'novo' | 'edicao'>('novo');
  readonly entradaId = signal<number | null>(null);
  readonly confirmada = signal(false);
  readonly carregando = signal(false);
  readonly salvando = signal(false);
  readonly erros = signal<string[]>([]);

  editavel(): boolean { return !this.confirmada(); }
  totalItem(i: LinhaItem): number { return (Number(i.quantidade) || 0) * (Number(i.precoUnitario) || 0) - (Number(i.desconto) || 0); }
  readonly totalProdutos = computed(() => this.itens().reduce((s, i) => s + this.totalItem(i), 0));
  totalNf(): number { return this.totalProdutos() + (+this.frete() || 0) + (+this.seguro() || 0) + (+this.despesas() || 0) - (+this.desconto() || 0) + (+this.ipiValor() || 0); }

  constructor() {
    forkJoin({
      fornecedores: this.lookups.fornecedores(),
      naturezas: this.lookups.naturezas(),
      produtos: this.lookups.produtos(),
      unidades: this.lookups.unidades(),
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe((lk) => {
      this.fornecedores.set(lk.fornecedores); this.naturezas.set(lk.naturezas);
      this.produtos.set(lk.produtos); this.unidades.set(lk.unidades);
    });

    this.rota.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((pm) => {
      this.erros.set([]);
      const idStr = pm.get('id');
      if (!idStr) { this.resetNovo(); return; }
      this.carregar(Number(idStr));
    });
  }

  private resetNovo(): void {
    this.modo.set('novo'); this.entradaId.set(null); this.confirmada.set(false);
    this.idFornecedor.set(null); this.idNatureza.set(null); this.docto.set(0); this.dataPedido.set('');
    this.prazoPagto.set(''); this.frete.set(0); this.seguro.set(0); this.despesas.set(0); this.desconto.set(0);
    this.ipiValor.set(0); this.observacao.set(''); this.itens.set([]); this.vencimentos.set([]);
  }

  addItem(): void { this.itens.update((a) => [...a, { idProduto: 0, idUnidade: 0, quantidade: 0, precoUnitario: 0, desconto: 0, icmsAliquota: 0 }]); }
  remItem(i: number): void { this.itens.update((a) => a.filter((_, x) => x !== i)); }
  setItem(i: number, c: keyof LinhaItem, v: number): void { this.itens.update((a) => a.map((l, x) => (x === i ? { ...l, [c]: v } : l))); }
  addVencto(): void { this.vencimentos.update((a) => [...a, { parcela: a.length + 1, dataVencto: '', valor: 0 }]); }
  remVencto(i: number): void { this.vencimentos.update((a) => a.filter((_, x) => x !== i).map((v, x) => ({ ...v, parcela: x + 1 }))); }
  setVencto(i: number, c: keyof LinhaVencto, v: string | number): void { this.vencimentos.update((a) => a.map((l, x) => (x === i ? { ...l, [c]: v } : l))); }

  private payload(): Record<string, unknown> {
    return {
      idFornecedor: this.idFornecedor() ?? 0, idNatureza: this.idNatureza() ?? 0, idTransp: 0, idFormaPagto: 0,
      docto: this.docto(), dataPedido: this.dataPedido(), prazoPagto: this.prazoPagto(),
      frete: this.frete(), seguro: this.seguro(), despesas: this.despesas(), desconto: this.desconto(), ipiValor: this.ipiValor(),
      observacao: this.observacao(),
      itens: this.itens().map((i) => ({ idProduto: i.idProduto, idUnidade: i.idUnidade, descrNotaFiscal: '', quantidade: i.quantidade, precoUnitario: i.precoUnitario, desconto: i.desconto, icmsAliquota: i.icmsAliquota })),
      vencimentos: this.vencimentos().map((v) => ({ parcela: v.parcela, dataVencto: v.dataVencto, valor: v.valor })),
    };
  }

  salvar(): void {
    this.erros.set([]); this.salvando.set(true);
    const req = this.modo() === 'novo' ? this.entradas.criar(this.payload()) : this.entradas.atualizar(this.entradaId()!, this.payload());
    req.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (e) => { this.salvando.set(false); this.snack.open('NF salva.', 'OK', { duration: 3000 });
        if (this.modo() === 'novo') void this.router.navigate(['/entradas', e.id]); else this.carregar(e.id); },
      error: (err: HttpErrorResponse) => { this.salvando.set(false); this.erros.set(this.extrairErros(err)); },
    });
  }

  confirmar(): void {
    const id = this.entradaId();
    if (id === null || !confirm('Confirmar a NF? Isso dá ENTRADA no estoque (atualiza saldo e custo médio).')) return;
    this.entradas.confirmar(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.snack.open('NF confirmada — entrada no estoque feita.', 'OK', { duration: 4000 }); this.carregar(id); },
      error: () => this.snack.open('Falha ao confirmar.', 'OK', { duration: 4000 }),
    });
  }

  cancelar(): void {
    const id = this.entradaId();
    if (id === null || !confirm('Cancelar a NF? Se confirmada, o estoque será estornado.')) return;
    this.entradas.cancelar(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.snack.open('NF cancelada.', 'OK', { duration: 3000 }); void this.router.navigate(['/entradas']); },
      error: () => this.snack.open('Falha ao cancelar.', 'OK', { duration: 4000 }),
    });
  }

  private carregar(id: number): void {
    this.modo.set('edicao'); this.entradaId.set(id); this.carregando.set(true);
    this.entradas.obter(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (e: EntradaDetalhe) => {
        this.idFornecedor.set(e.idFornecedor || null); this.idNatureza.set(e.idNatureza || null);
        this.docto.set(e.docto); this.dataPedido.set(e.dataPedido); this.prazoPagto.set(e.prazoPagto);
        this.frete.set(e.frete); this.seguro.set(e.seguro); this.despesas.set(e.despesas); this.desconto.set(e.desconto);
        this.ipiValor.set(e.ipiValor); this.observacao.set(e.observacao); this.confirmada.set(e.confirmada);
        this.itens.set((e.itens ?? []).map((i) => ({ idProduto: i.idProduto, idUnidade: i.idUnidade, quantidade: i.quantidade, precoUnitario: i.precoUnitario, desconto: i.desconto, icmsAliquota: i.icmsAliquota })));
        this.vencimentos.set((e.vencimentos ?? []).map((v) => ({ parcela: v.parcela, dataVencto: v.dataVencto, valor: v.valor })));
        this.carregando.set(false);
      },
      error: () => { this.carregando.set(false); this.snack.open('NF não encontrada.', 'OK', { duration: 4000 }); },
    });
  }

  private extrairErros(err: HttpErrorResponse): string[] {
    const corpo = err.error;
    if (corpo?.erros && Array.isArray(corpo.erros)) return corpo.erros;
    if (corpo?.errors && typeof corpo.errors === 'object') return Object.values(corpo.errors as Record<string, string[]>).flat();
    return ['Não foi possível salvar a NF.'];
  }
}
