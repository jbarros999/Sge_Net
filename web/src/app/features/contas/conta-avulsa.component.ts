import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CurrencyPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { MatAutocompleteModule } from '@angular/material/autocomplete';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { SgeDecimalInputDirective } from '../../shared/sge-decimal-input.directive';
import { MatSnackBar } from '@angular/material/snack-bar';
import { debounceTime, Subject, switchMap } from 'rxjs';
import { ContasService } from '../../core/contas.service';
import { LookupsService } from '../../core/lookups.service';
import { ItemLookup } from '../../core/models/item-lookup';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';

interface LinhaParcela { parcela: number; vencto: string; valor: number; }

/**
 * Cadastro de TÍTULO AVULSO (a receber/pagar, sem pedido). Fiel ao legado: o correntista vai em
 * arq_*.idDebito; parcelas digitadas manualmente (com helper "gerar"). A soma das parcelas deve
 * fechar com o valor do título (validado no servidor).
 */
@Component({
  selector: 'app-conta-avulsa',
  imports: [
    FormsModule, CurrencyPipe, SgePageHeaderComponent,
    MatAutocompleteModule, MatButtonModule, MatIconModule, MatFormFieldModule, MatInputModule, MatSelectModule,
    SgeDecimalInputDirective,
  ],
  template: `
    <sge-page-header [titulo]="(tipo === 'pagar' ? 'Novo título a pagar' : 'Novo título a receber')" icone="note_add" />

    <div class="av">
      <section class="bloco">
        <mat-form-field appearance="outline" class="c2">
          <mat-label>Cliente / Fornecedor</mat-label>
          <input matInput [matAutocomplete]="ac" [(ngModel)]="correntistaTexto" (ngModelChange)="buscarCorrentista($event)" placeholder="Digite para buscar" />
          <mat-autocomplete #ac="matAutocomplete" (optionSelected)="selecionarCorrentista($event.option.value)">
            @for (c of correntistas(); track c.id) { <mat-option [value]="c">{{ c.descricao }}</mat-option> }
          </mat-autocomplete>
        </mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Documento</mat-label>
          <input matInput [(ngModel)]="documento" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Valor do título</mat-label>
          <input matInput type="text" inputmode="decimal" sgeDecimalInput [(ngModel)]="valor" /></mat-form-field>
      </section>

      <section class="bloco">
        <mat-form-field appearance="outline"><mat-label>Forma de pagamento</mat-label>
          <mat-select [(ngModel)]="idFormaPagto">
            <mat-option [value]="0">—</mat-option>
            @for (f of formas(); track f.id) { <mat-option [value]="f.id">{{ f.descricao }}</mat-option> }
          </mat-select></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Fórmula de pagamento</mat-label>
          <mat-select [(ngModel)]="idFormulaPagto">
            <mat-option [value]="0">—</mat-option>
            @for (f of formulas(); track f.id) { <mat-option [value]="f.id">{{ f.descricao }}</mat-option> }
          </mat-select></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Transação contábil</mat-label>
          <mat-select [(ngModel)]="idTransContabil">
            <mat-option [value]="0">—</mat-option>
            @for (t of transacoes(); track t.id) { <mat-option [value]="t.id">{{ t.descricao }}</mat-option> }
          </mat-select></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Competência</mat-label>
          <input matInput type="date" [(ngModel)]="competencia" /></mat-form-field>
      </section>

      <section class="bloco">
        <mat-form-field appearance="outline" class="c4"><mat-label>Histórico</mat-label>
          <input matInput [(ngModel)]="historico" /></mat-form-field>
      </section>

      <section class="parc">
        <div class="parc__top">
          <strong>Parcelas</strong>
          <span class="soma" [class.erro]="!somaFecha()">soma {{ somaParcelas() | currency:'BRL':'symbol':'1.2-2' }} / título {{ (valor() || 0) | currency:'BRL':'symbol':'1.2-2' }}</span>
          <span class="gap"></span>
          <mat-form-field appearance="outline" class="nger"><mat-label>Nº parcelas</mat-label>
            <input matInput type="number" min="1" [(ngModel)]="qtdGerar" /></mat-form-field>
          <button mat-stroked-button (click)="gerarParcelas()"><mat-icon>auto_awesome</mat-icon> Gerar</button>
          <button mat-stroked-button (click)="addParcela()"><mat-icon>add</mat-icon> Linha</button>
        </div>
        <table class="grade">
          <thead><tr><th>#</th><th>Vencimento</th><th class="n">Valor</th><th></th></tr></thead>
          <tbody>
            @for (p of parcelas(); track $index) {
              <tr>
                <td>{{ p.parcela }}</td>
                <td><input type="date" [(ngModel)]="p.vencto" /></td>
                <td class="n"><input type="text" inputmode="decimal" sgeDecimalInput [(ngModel)]="p.valor" /></td>
                <td><button mat-icon-button color="warn" (click)="removeParcela($index)"><mat-icon>delete</mat-icon></button></td>
              </tr>
            } @empty { <tr><td colspan="4" class="vazio">Sem parcelas. Use “Gerar” ou “Linha”.</td></tr> }
          </tbody>
        </table>
      </section>

      <div class="acoes">
        <button mat-stroked-button (click)="voltar()">Cancelar</button>
        <button mat-flat-button class="sge-btn-brand" [disabled]="salvando()" (click)="salvar()">
          <mat-icon>save</mat-icon> Salvar título
        </button>
      </div>
    </div>
  `,
  styles: [`
    .av { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; max-width: 900px; }
    .bloco { display: flex; gap: .8rem; flex-wrap: wrap; } .bloco > mat-form-field { flex: 1; min-width: 180px; }
    .bloco .c2 { flex: 2; } .bloco .c4 { flex: 4; }
    .parc { border: 1px solid #edeef3; border-radius: 6px; padding: .6rem; }
    .parc__top { display: flex; align-items: center; gap: .6rem; margin-bottom: .4rem; }
    .parc__top .gap { flex: 1; } .parc__top .nger { width: 110px; } .parc__top .soma.erro { color: #c62828; }
    .grade { width: 100%; border-collapse: collapse; font-size: .85rem; }
    .grade th, .grade td { text-align: left; padding: .2rem .5rem; border-bottom: 1px solid #f0f1f5; }
    .grade th.n, .grade td.n { text-align: right; }
    .grade input { width: 100%; border: 1px solid #dfe1ee; border-radius: 4px; padding: .2rem .3rem; }
    .grade td.n input { text-align: right; }
    .vazio { color: rgba(0,0,0,.5); font-style: italic; }
    .acoes { display: flex; gap: .6rem; justify-content: flex-end; }
  `],
})
export class ContaAvulsaComponent {
  private readonly contas = inject(ContasService);
  private readonly lookups = inject(LookupsService);
  private readonly snack = inject(MatSnackBar);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  readonly tipo = (this.route.snapshot.data['tipo'] as string) ?? 'receber';

  readonly correntistas = signal<ItemLookup[]>([]);
  readonly correntistaTexto = signal('');
  readonly idCorrentista = signal(0);
  readonly documento = signal('');
  readonly valor = signal<number | null>(null);
  readonly idFormaPagto = signal(0);
  readonly idFormulaPagto = signal(0);
  readonly idTransContabil = signal(0);
  readonly competencia = signal('');
  readonly historico = signal('');
  readonly parcelas = signal<LinhaParcela[]>([]);
  readonly qtdGerar = signal(1);
  readonly salvando = signal(false);

  readonly formas = signal<ItemLookup[]>([]);
  readonly formulas = signal<ItemLookup[]>([]);
  readonly transacoes = signal<ItemLookup[]>([]);

  readonly somaParcelas = computed(() => this.parcelas().reduce((s, p) => s + (Number(p.valor) || 0), 0));
  readonly somaFecha = computed(() => Math.abs(this.somaParcelas() - (Number(this.valor()) || 0)) <= 0.01);

  private readonly busca$ = new Subject<string>();

  constructor() {
    this.lookups.formasPagamento().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((f) => this.formas.set(f));
    this.lookups.formulasPagamento().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((f) => this.formulas.set(f));
    this.lookups.transacoesContabeis().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((t) => this.transacoes.set(t));
    this.busca$.pipe(
      debounceTime(250),
      switchMap((termo) => this.lookups.correntistas(termo)),
      takeUntilDestroyed(this.destroyRef),
    ).subscribe((cs) => this.correntistas.set(cs));
  }

  buscarCorrentista(valor: string | ItemLookup): void {
    if (typeof valor === 'string') { this.idCorrentista.set(0); this.busca$.next(valor); }
  }
  selecionarCorrentista(c: ItemLookup): void {
    this.idCorrentista.set(c.id);
    this.correntistaTexto.set(c.descricao);
  }

  addParcela(): void {
    const n = this.parcelas().length + 1;
    this.parcelas.update((ps) => [...ps, { parcela: n, vencto: this.hoje(), valor: 0 }]);
  }
  removeParcela(i: number): void {
    this.parcelas.update((ps) => ps.filter((_, idx) => idx !== i).map((p, idx) => ({ ...p, parcela: idx + 1 })));
  }
  /** Divide o valor do título em N parcelas mensais a partir de hoje (resto na 1ª, fiel à praxe). */
  gerarParcelas(): void {
    const n = Math.max(1, Math.floor(Number(this.qtdGerar()) || 1));
    const total = Number(this.valor()) || 0;
    const base = Math.floor((total / n) * 100) / 100;
    const linhas: LinhaParcela[] = [];
    for (let i = 0; i < n; i++) {
      const v = i === 0 ? +(total - base * (n - 1)).toFixed(2) : base;
      linhas.push({ parcela: i + 1, vencto: this.somarMeses(i), valor: v });
    }
    this.parcelas.set(linhas);
  }

  salvar(): void {
    const erros: string[] = [];
    if (!this.idCorrentista()) erros.push('Selecione o cliente/fornecedor.');
    if (!this.documento().trim()) erros.push('Informe o documento.');
    if (!this.valor() || (this.valor() ?? 0) <= 0) erros.push('Informe o valor do título.');
    if (this.parcelas().length === 0) erros.push('Adicione ao menos uma parcela.');
    if (this.parcelas().length && !this.somaFecha()) erros.push('A soma das parcelas deve igualar o valor do título.');
    if (erros.length) { this.snack.open(erros.join(' '), 'OK', { duration: 5000 }); return; }

    const body = {
      idCorrentista: this.idCorrentista(), idEmpresa: 0, idVendedor: 0, idTipoDocto: 0,
      idFormulaPagto: this.idFormulaPagto(), idFormaPagto: this.idFormaPagto(), idTransContabil: this.idTransContabil(),
      documento: this.documento().trim(), dataCompetencia: this.epoch(this.competencia()),
      valor: Number(this.valor()), prazoPagto: '', historico: this.historico(),
      parcelas: this.parcelas().map((p) => ({ parcela: p.parcela, dataVencto: this.epoch(p.vencto), valor: Number(p.valor) })),
    };
    this.salvando.set(true);
    this.contas.criarAvulso(this.tipo, body).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (r) => { this.snack.open('Título criado.', 'OK', { duration: 3000 }); this.router.navigate(['..', r.id], { relativeTo: this.route }); },
      error: (e) => {
        this.salvando.set(false);
        const ers = e?.error?.erros as string[] | undefined;
        this.snack.open(ers?.length ? ers.join(' ') : 'Falha ao criar o título.', 'OK', { duration: 6000 });
      },
    });
  }

  voltar(): void { this.router.navigate(['..'], { relativeTo: this.route }); }

  private epoch(d: string): number { return d ? Math.floor(new Date(d + 'T00:00:00').getTime() / 1000) : 0; }
  private hoje(): string { return this.iso(new Date()); }
  private somarMeses(m: number): string { const d = new Date(); d.setMonth(d.getMonth() + m); return this.iso(d); }
  private iso(d: Date): string {
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
  }
}
