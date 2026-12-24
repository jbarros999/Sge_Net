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
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ItemLookup } from '../../core/models/item-lookup';
import { AuthService } from '../../core/auth.service';
import { LookupsService } from '../../core/lookups.service';
import { LotesService } from '../../core/lotes.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';
import { SgeEnterNextDirective } from '../../shared/sge-ficha/sge-enter-next.directive';
import { SgeDecimalInputDirective } from '../../shared/sge-decimal-input.directive';

/** Linha editável de item do lote. */
interface LinhaItem {
  idProduto: number;
  idUnidade: number;
  qtdeRecebida: number;
  pesoRecebido: number;
  valorUnitario: number;
  qtdePerda: number;
  pesoPerda: number;
}

const LINHA_VAZIA: LinhaItem = {
  idProduto: 0, idUnidade: 0, qtdeRecebida: 0, pesoRecebido: 0, valorUnitario: 0, qtdePerda: 0, pesoPerda: 0,
};

/**
 * Ficha de Recebimento de Lote (arq_loterecto). Header = produtor + nº + datas; itens = matérias-primas
 * recebidas (qtde/peso/valor/perdas) numa grade inline. Salva header + itens juntos (DELETE+reinsert no back).
 * Status é automático pela flag MateriaPrima do produto (MP → Aberto; senão Baixado) — não editável aqui.
 */
@Component({
  selector: 'app-lotes-ficha',
  imports: [
    RouterLink, FormsModule, DecimalPipe, SgePageHeaderComponent, SgeEnterNextDirective,
    MatButtonModule, MatIconModule, MatProgressBarModule, MatTooltipModule,
    MatFormFieldModule, MatSelectModule, MatInputModule, SgeDecimalInputDirective,
  ],
  template: `
    <sge-page-header [titulo]="modo() === 'novo' ? 'Novo lote' : 'Lote de recebimento'" icone="inventory">
      <a mat-icon-button routerLink="/lotes" aria-label="Voltar à lista" matTooltip="Voltar">
        <mat-icon>arrow_back</mat-icon>
      </a>
    </sge-page-header>

    <div class="ficha-page" sgeEnterNext>
      @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }

      @if (erros().length) {
        <div class="erros">@for (e of erros(); track e) { <p>{{ e }}</p> }</div>
      }

      <section class="cab">
        <mat-form-field appearance="outline" class="c-prod">
          <mat-label>Produtor / Fornecedor</mat-label>
          <mat-select [(ngModel)]="idCorrentista">
            @for (p of produtores(); track p.id) { <mat-option [value]="p.id">{{ p.descricao }}</mat-option> }
          </mat-select>
        </mat-form-field>
        <mat-form-field appearance="outline" class="c-num">
          <mat-label>Nº do lote</mat-label>
          <input matInput type="number" [(ngModel)]="loteNumero" />
        </mat-form-field>
        <mat-form-field appearance="outline" class="c-data">
          <mat-label>Recebimento</mat-label>
          <input matInput type="date" [(ngModel)]="dataRecto" />
        </mat-form-field>
        <mat-form-field appearance="outline" class="c-data">
          <mat-label>Colheita</mat-label>
          <input matInput type="date" [(ngModel)]="dataColheita" />
        </mat-form-field>
        <mat-form-field appearance="outline" class="c-num">
          <mat-label>Valor perdas</mat-label>
          <input matInput type="text" inputmode="decimal" sgeDecimalInput [(ngModel)]="valorPerdas" />
        </mat-form-field>
        <mat-form-field appearance="outline" class="c-obs">
          <mat-label>Observação</mat-label>
          <input matInput [(ngModel)]="observacao" />
        </mat-form-field>
        @if (modo() === 'edicao') {
          <span class="status" [class.status--aberto]="idStatus() === 220">{{ statusTexto() }}</span>
        }
      </section>

      <section class="itens">
        <div class="itens__cab">
          <h3>Itens recebidos</h3>
          <button mat-stroked-button class="sge-btn-brand-contrast" (click)="adicionar()">
            <mat-icon>add</mat-icon> Adicionar item
          </button>
        </div>

        @if (itens().length) {
          <table class="grade">
            <thead>
              <tr>
                <th>Produto</th><th>Un</th><th class="n">Qtde</th><th class="n">Peso</th>
                <th class="n">Vl. unit.</th><th class="n">Vl. total</th><th class="n">Qt. perda</th><th class="n">Pс. perda</th><th class="a"></th>
              </tr>
            </thead>
            <tbody>
              @for (item of itens(); track $index) {
                <tr>
                  <td class="prod">
                    <select class="celsel" [ngModel]="item.idProduto" (ngModelChange)="set($index, 'idProduto', $event)">
                      <option [ngValue]="0">— produto —</option>
                      @for (p of produtos(); track p.id) { <option [ngValue]="p.id">{{ p.descricao }}</option> }
                    </select>
                  </td>
                  <td class="un">
                    <select class="celsel celsel--un" [ngModel]="item.idUnidade" (ngModelChange)="set($index, 'idUnidade', $event)">
                      <option [ngValue]="0">—</option>
                      @for (u of unidades(); track u.id) { <option [ngValue]="u.id">{{ u.descricao }}</option> }
                    </select>
                  </td>
                  <td class="n"><input class="cel" type="text" inputmode="decimal" sgeDecimalInput [ngModel]="item.qtdeRecebida" (ngModelChange)="set($index, 'qtdeRecebida', $event)" /></td>
                  <td class="n"><input class="cel" type="text" inputmode="decimal" sgeDecimalInput [ngModel]="item.pesoRecebido" (ngModelChange)="set($index, 'pesoRecebido', $event)" /></td>
                  <td class="n"><input class="cel" type="text" inputmode="decimal" sgeDecimalInput [ngModel]="item.valorUnitario" (ngModelChange)="set($index, 'valorUnitario', $event)" /></td>
                  <td class="n total">{{ (item.qtdeRecebida * item.valorUnitario) | number:'1.2-2' }}</td>
                  <td class="n"><input class="cel" type="text" inputmode="decimal" sgeDecimalInput [ngModel]="item.qtdePerda" (ngModelChange)="set($index, 'qtdePerda', $event)" /></td>
                  <td class="n"><input class="cel" type="text" inputmode="decimal" sgeDecimalInput [ngModel]="item.pesoPerda" (ngModelChange)="set($index, 'pesoPerda', $event)" /></td>
                  <td class="a"><button mat-icon-button matTooltip="Remover" (click)="remover($index)"><mat-icon>delete</mat-icon></button></td>
                </tr>
              }
            </tbody>
            <tfoot>
              <tr><td colspan="5">Total ({{ itens().length }} itens)</td><td class="n total">{{ valorTotal() | number:'1.2-2' }}</td><td colspan="3"></td></tr>
            </tfoot>
          </table>
        } @else {
          <p class="vazio">Nenhum item. Use “Adicionar item”.</p>
        }
      </section>

      <div class="ficha-page__acoes">
        @if (podeSalvar()) {
          <button mat-flat-button class="sge-btn-brand" [disabled]="salvando()" (click)="salvar()">
            <mat-icon>save</mat-icon> Salvar
          </button>
        }
        <button mat-stroked-button routerLink="/lotes"><mat-icon>arrow_back</mat-icon> Voltar à lista</button>
        @if (auth.podeIncluir(rotina)) {
          <button mat-stroked-button (click)="novo()"><mat-icon>add</mat-icon> Novo</button>
        }
        @if (modo() === 'edicao' && auth.podeExcluir(rotina)) {
          <button mat-stroked-button color="warn" (click)="cancelar()"><mat-icon>block</mat-icon> Cancelar lote</button>
        }
      </div>
    </div>
  `,
  styles: [`
    .ficha-page { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .ficha-page__acoes { display: flex; gap: .5rem; flex-wrap: wrap; }
    .erros { background: #fdecea; border: 1px solid #f5c6cb; border-radius: 6px; padding: .5rem 1rem; color: #842029; }
    .erros p { margin: .15rem 0; }
    /* Cabeçalho: grade alinhada (sem flex-wrap bagunçado) */
    .cab { display: grid; grid-template-columns: minmax(240px, 2fr) 110px 150px 150px 130px minmax(200px, 1fr); gap: .25rem .75rem; align-items: start; }
    .cab mat-form-field { width: 100%; }
    .status { justify-self: start; align-self: center; padding: .2rem .6rem; border-radius: 12px; background: #eee; font-size: .8rem; font-weight: 600; }
    .status--aberto { background: #e8f5e9; color: #2e7d32; }
    @media (max-width: 900px) { .cab { grid-template-columns: 1fr 1fr; } }

    .itens__cab { display: flex; align-items: center; justify-content: space-between; margin-bottom: .25rem; }
    .itens__cab h3 { margin: 0; color: var(--sge-brand, #283593); }
    .grade { width: 100%; border-collapse: collapse; font-size: .85rem; }
    .grade th, .grade td { text-align: left; padding: .15rem .4rem; border-bottom: 1px solid #edeef3; vertical-align: middle; }
    .grade th { font-size: .75rem; color: rgba(0,0,0,.72); font-weight: 600; background: #eef0f8; }
    .grade th.n, .grade td.n { text-align: right; } .grade th.a, .grade td.a { width: 44px; text-align: center; }
    .grade td.prod { min-width: 220px; } .grade td.un { width: 96px; }
    .grade td.n { width: 96px; } .grade td.total { font-weight: 600; }
    .grade tbody tr:nth-child(even) { background: #f6f7fb; }
    /* Inputs/selects compactos (estilo DataTables/pedido) — entram no fluxo do ENTER */
    .cel { width: 88px; text-align: right; border: 1px solid #cfd2e0; border-radius: 4px; padding: 2px 5px; font: inherit; }
    .celsel { width: 100%; border: 1px solid #cfd2e0; border-radius: 4px; padding: 2px 4px; font: inherit; background: #fff; }
    .celsel--un { width: 88px; }
    .cel:focus, .celsel:focus { outline: 2px solid var(--sge-brand, #283593); outline-offset: -1px; }
    .grade .a button.mat-mdc-icon-button { width: 30px; height: 30px; padding: 3px; }
    .grade tfoot td { font-weight: 600; border-top: 2px solid #dfe1ee; }
    .vazio { color: rgba(0,0,0,.55); font-style: italic; }
  `],
})
export class LotesFichaComponent {
  private readonly lotes = inject(LotesService);
  private readonly lookups = inject(LookupsService);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snack = inject(MatSnackBar);
  protected readonly auth = inject(AuthService);

  /** idRotina de Lotes — base do gating dos botões. */
  protected readonly rotina = 125;

  readonly produtores = signal<ItemLookup[]>([]);
  readonly produtos = signal<ItemLookup[]>([]);
  readonly unidades = signal<ItemLookup[]>([]);

  readonly idCorrentista = signal<number | null>(null);
  readonly loteNumero = signal<number | null>(null);
  readonly dataRecto = signal('');
  readonly dataColheita = signal('');
  readonly valorPerdas = signal(0);
  readonly observacao = signal('');
  readonly idStatus = signal(0);
  readonly itens = signal<LinhaItem[]>([]);

  readonly modo = signal<'novo' | 'edicao'>('novo');
  readonly loteId = signal<number | null>(null);
  readonly carregando = signal(false);
  readonly salvando = signal(false);
  readonly erros = signal<string[]>([]);

  readonly valorTotal = computed(() =>
    this.itens().reduce((s, i) => s + (Number(i.qtdeRecebida) || 0) * (Number(i.valorUnitario) || 0), 0));

  statusTexto(): string {
    return this.idStatus() === 220 ? 'Aberto' : this.idStatus() === 222 ? 'Cancelado' : 'Baixado';
  }

  podeSalvar(): boolean {
    return this.modo() === 'novo' ? this.auth.podeIncluir(this.rotina) : this.auth.podeAlterar(this.rotina);
  }

  constructor() {
    forkJoin({
      produtores: this.lookups.correntistas(),
      produtos: this.lookups.produtos(),
      unidades: this.lookups.unidades(),
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe((lk) => {
      this.produtores.set(lk.produtores);
      this.produtos.set(lk.produtos);
      this.unidades.set(lk.unidades);
    });

    this.rota.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((pm) => {
      this.erros.set([]);
      const idStr = pm.get('id');
      if (!idStr) {
        this.modo.set('novo');
        this.loteId.set(null);
        this.idCorrentista.set(null);
        // Pré-preenche o nº quando veio de "Nova entrega" de um lote existente.
        const numQp = this.rota.snapshot.queryParamMap.get('numero');
        this.loteNumero.set(numQp ? Number(numQp) : null);
        this.dataRecto.set('');
        this.dataColheita.set('');
        this.valorPerdas.set(0);
        this.observacao.set('');
        this.idStatus.set(0);
        this.itens.set([]);
        return;
      }
      this.carregar(Number(idStr));
    });
  }

  adicionar(): void { this.itens.update((arr) => [...arr, { ...LINHA_VAZIA }]); }
  remover(indice: number): void { this.itens.update((arr) => arr.filter((_, i) => i !== indice)); }
  set(indice: number, campo: keyof LinhaItem, valor: number): void {
    this.itens.update((arr) => arr.map((l, i) => (i === indice ? { ...l, [campo]: valor } : l)));
  }

  salvar(): void {
    this.erros.set([]);
    this.salvando.set(true);
    const dados = {
      idCorrentista: this.idCorrentista() ?? 0,
      loteNumero: this.loteNumero() ?? 0,
      dataRecto: this.dataRecto(),
      dataColheita: this.dataColheita(),
      valorPerdas: this.valorPerdas() ?? 0,
      observacao: this.observacao(),
      itens: this.itens().map((i) => ({
        idProduto: i.idProduto, idUnidade: i.idUnidade, qtdeRecebida: i.qtdeRecebida, pesoRecebido: i.pesoRecebido,
        valorUnitario: i.valorUnitario, valorTotal: (Number(i.qtdeRecebida) || 0) * (Number(i.valorUnitario) || 0),
        qtdePerda: i.qtdePerda, pesoPerda: i.pesoPerda,
      })),
    };
    const req = this.modo() === 'novo'
      ? this.lotes.criar(dados)
      : this.lotes.atualizar(this.loteId()!, dados);

    req.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (l) => {
        this.salvando.set(false);
        this.snack.open('Lote salvo com sucesso.', 'OK', { duration: 3000 });
        if (this.modo() === 'novo') void this.router.navigate(['/lotes', l.id]);
        else this.carregar(l.id);
      },
      error: (err: HttpErrorResponse) => {
        this.salvando.set(false);
        this.erros.set(this.extrairErros(err));
      },
    });
  }

  novo(): void { void this.router.navigate(['/lotes', 'novo']); }

  cancelar(): void {
    const id = this.loteId();
    if (id === null || !confirm('Confirma o cancelamento deste lote?')) return;
    this.lotes.cancelar(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.snack.open('Lote cancelado.', 'OK', { duration: 3000 });
        void this.router.navigate(['/lotes']);
      },
      error: () => this.snack.open('Falha ao cancelar.', 'OK', { duration: 4000 }),
    });
  }

  private carregar(id: number): void {
    this.modo.set('edicao');
    this.loteId.set(id);
    this.carregando.set(true);
    this.lotes.obter(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (l) => {
        this.idCorrentista.set(l.idCorrentista);
        this.loteNumero.set(l.loteNumero);
        this.dataRecto.set(l.dataRecto);
        this.dataColheita.set(l.dataColheita);
        this.valorPerdas.set(l.valorPerdas);
        this.observacao.set(l.observacao);
        this.idStatus.set(l.idStatus);
        this.itens.set((l.itens ?? []).map((i) => ({
          idProduto: i.idProduto, idUnidade: i.idUnidade, qtdeRecebida: i.qtdeRecebida, pesoRecebido: i.pesoRecebido,
          valorUnitario: i.valorUnitario, qtdePerda: i.qtdePerda, pesoPerda: i.pesoPerda,
        })));
        this.carregando.set(false);
      },
      error: () => {
        this.carregando.set(false);
        this.snack.open('Lote não encontrado.', 'OK', { duration: 4000 });
      },
    });
  }

  private extrairErros(err: HttpErrorResponse): string[] {
    const corpo = err.error;
    if (corpo?.erros && Array.isArray(corpo.erros)) return corpo.erros;
    if (corpo?.errors && typeof corpo.errors === 'object') {
      return Object.values(corpo.errors as Record<string, string[]>).flat();
    }
    return ['Não foi possível salvar o lote.'];
  }
}
