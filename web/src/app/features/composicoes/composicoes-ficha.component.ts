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
import { AuthService } from '../../core/auth.service';
import { LookupsService } from '../../core/lookups.service';
import { ComposicoesService } from '../../core/composicoes.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';
import { SgeEnterNextDirective } from '../../shared/sge-ficha/sge-enter-next.directive';
import { SgeDecimalInputDirective } from '../../shared/sge-decimal-input.directive';

/** Linha editável de item (matéria-prima + peso). */
interface LinhaItem {
  idProduto: number;
  peso: number;
}

/**
 * Ficha de Composição (BOM/receita). Header = produto acabado (PA); itens = matérias-primas × peso,
 * numa grade inline (paridade com o grid do legado). Salva header + itens juntos (DELETE+reinsert no back).
 */
@Component({
  selector: 'app-composicoes-ficha',
  imports: [
    RouterLink, FormsModule, DecimalPipe, SgePageHeaderComponent, SgeEnterNextDirective,
    MatButtonModule, MatIconModule, MatProgressBarModule, MatTooltipModule,
    MatFormFieldModule, MatSelectModule, MatInputModule, SgeDecimalInputDirective,
  ],
  template: `
    <sge-page-header [titulo]="modo() === 'novo' ? 'Nova composição' : 'Composição'" icone="science">
      <a mat-icon-button routerLink="/composicoes" aria-label="Voltar à lista" matTooltip="Voltar">
        <mat-icon>arrow_back</mat-icon>
      </a>
    </sge-page-header>

    <div class="ficha-page" sgeEnterNext>
      @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }

      @if (erros().length) {
        <div class="erros">
          @for (e of erros(); track e) { <p>{{ e }}</p> }
        </div>
      }

      <section class="cab">
        <mat-form-field appearance="outline" class="cab__pa">
          <mat-label>Produto acabado</mat-label>
          <mat-select [(ngModel)]="idProduto" [disabled]="modo() === 'edicao'">
            @for (p of produtos(); track p.id) {
              <mat-option [value]="p.id">{{ p.descricao }}</mat-option>
            }
          </mat-select>
        </mat-form-field>
      </section>

      <section class="itens">
        <div class="itens__cab">
          <h3>Matérias-primas</h3>
          <button mat-stroked-button class="sge-btn-brand-contrast" (click)="adicionar()">
            <mat-icon>add</mat-icon> Adicionar item
          </button>
        </div>

        @if (itens().length) {
          <table class="grade">
            <thead>
              <tr><th>Matéria-prima</th><th class="grade__peso">Peso</th><th class="grade__acoes"></th></tr>
            </thead>
            <tbody>
              @for (item of itens(); track $index) {
                <tr>
                  <td>
                    <select class="celsel" [ngModel]="item.idProduto" (ngModelChange)="setProduto($index, $event)">
                      <option [ngValue]="0">— matéria-prima —</option>
                      @for (p of produtos(); track p.id) { <option [ngValue]="p.id">{{ p.descricao }}</option> }
                    </select>
                  </td>
                  <td class="grade__peso">
                    <input class="cel" type="text" inputmode="decimal" sgeDecimalInput min="0"
                           [ngModel]="item.peso" (ngModelChange)="setPeso($index, $event)" />
                  </td>
                  <td class="grade__acoes">
                    <button mat-icon-button matTooltip="Remover" (click)="remover($index)">
                      <mat-icon>delete</mat-icon>
                    </button>
                  </td>
                </tr>
              }
            </tbody>
            <tfoot>
              <tr><td>Total ({{ itens().length }} itens)</td><td class="grade__peso">{{ pesoTotal() | number:'1.2-2' }}</td><td></td></tr>
            </tfoot>
          </table>
        } @else {
          <p class="vazio">Nenhuma matéria-prima. Use “Adicionar item”.</p>
        }
      </section>

      <div class="ficha-page__acoes">
        @if (podeSalvar()) {
          <button mat-flat-button class="sge-btn-brand" [disabled]="salvando()" (click)="salvar()">
            <mat-icon>save</mat-icon> Salvar
          </button>
        }
        <button mat-stroked-button routerLink="/composicoes"><mat-icon>arrow_back</mat-icon> Voltar à lista</button>
        @if (auth.podeIncluir(rotina)) {
          <button mat-stroked-button (click)="novo()"><mat-icon>add</mat-icon> Novo</button>
        }
        @if (modo() === 'edicao' && auth.podeExcluir(rotina)) {
          <button mat-stroked-button color="warn" (click)="excluir()"><mat-icon>delete</mat-icon> Excluir</button>
        }
      </div>
    </div>
  `,
  styles: [`
    .ficha-page { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .ficha-page__acoes { display: flex; gap: .5rem; flex-wrap: wrap; }
    .erros { background: #fdecea; border: 1px solid #f5c6cb; border-radius: 6px; padding: .5rem 1rem; color: #842029; }
    .erros p { margin: .15rem 0; }
    .cab__pa { width: 100%; max-width: 640px; }
    .itens__cab { display: flex; align-items: center; justify-content: space-between; margin-bottom: .25rem; }
    .itens__cab h3 { margin: 0; color: var(--sge-brand, #283593); }
    .grade { width: 100%; border-collapse: collapse; font-size: .85rem; }
    .grade th, .grade td { text-align: left; padding: .15rem .5rem; border-bottom: 1px solid #edeef3; vertical-align: middle; }
    .grade th { font-size: .75rem; color: rgba(0,0,0,.72); font-weight: 600; background: #eef0f8; }
    .grade__peso { width: 160px; text-align: right; }
    .grade__acoes { width: 48px; text-align: center; }
    .grade tbody tr:nth-child(even) { background: #f6f7fb; }
    .cel { width: 130px; text-align: right; border: 1px solid #cfd2e0; border-radius: 4px; padding: 2px 5px; font: inherit; }
    .celsel { width: 100%; border: 1px solid #cfd2e0; border-radius: 4px; padding: 2px 4px; font: inherit; background: #fff; }
    .cel:focus, .celsel:focus { outline: 2px solid var(--sge-brand, #283593); outline-offset: -1px; }
    .grade__acoes button.mat-mdc-icon-button { width: 30px; height: 30px; padding: 3px; }
    .grade tfoot td { font-weight: 600; border-top: 2px solid #dfe1ee; }
    .vazio { color: rgba(0,0,0,.55); font-style: italic; }
  `],
})
export class ComposicoesFichaComponent {
  private readonly composicoes = inject(ComposicoesService);
  private readonly lookups = inject(LookupsService);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snack = inject(MatSnackBar);
  protected readonly auth = inject(AuthService);

  /** idRotina de Composição — base do gating dos botões. */
  protected readonly rotina = 123;

  readonly produtos = signal<ItemLookup[]>([]);
  readonly idProduto = signal<number | null>(null);
  readonly itens = signal<LinhaItem[]>([]);
  readonly modo = signal<'novo' | 'edicao'>('novo');
  readonly composicaoId = signal<number | null>(null);
  readonly carregando = signal(false);
  readonly salvando = signal(false);
  readonly erros = signal<string[]>([]);

  readonly pesoTotal = computed(() => this.itens().reduce((s, i) => s + (Number(i.peso) || 0), 0));

  podeSalvar(): boolean {
    return this.modo() === 'novo' ? this.auth.podeIncluir(this.rotina) : this.auth.podeAlterar(this.rotina);
  }

  constructor() {
    this.lookups.produtos().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((ps) => this.produtos.set(ps));

    this.rota.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((pm) => {
      this.erros.set([]);
      const idStr = pm.get('id');
      if (!idStr) {
        this.modo.set('novo');
        this.composicaoId.set(null);
        this.idProduto.set(null);
        this.itens.set([]);
        return;
      }
      this.carregar(Number(idStr));
    });
  }

  adicionar(): void {
    this.itens.update((arr) => [...arr, { idProduto: 0, peso: 0 }]);
  }

  remover(indice: number): void {
    this.itens.update((arr) => arr.filter((_, i) => i !== indice));
  }

  setProduto(indice: number, idProduto: number): void {
    this.itens.update((arr) => arr.map((l, i) => (i === indice ? { ...l, idProduto } : l)));
  }

  setPeso(indice: number, peso: number): void {
    this.itens.update((arr) => arr.map((l, i) => (i === indice ? { ...l, peso } : l)));
  }

  salvar(): void {
    this.erros.set([]);
    this.salvando.set(true);
    const dados = {
      idProduto: this.idProduto() ?? 0,
      itens: this.itens().map((i) => ({ idProduto: i.idProduto, peso: i.peso })),
    };
    const req = this.modo() === 'novo'
      ? this.composicoes.criar(dados)
      : this.composicoes.atualizar(this.composicaoId()!, dados);

    req.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (c) => {
        this.salvando.set(false);
        this.snack.open('Composição salva com sucesso.', 'OK', { duration: 3000 });
        if (this.modo() === 'novo') void this.router.navigate(['/composicoes', c.id]);
        else this.carregar(c.id);
      },
      error: (err: HttpErrorResponse) => {
        this.salvando.set(false);
        this.erros.set(this.extrairErros(err));
      },
    });
  }

  novo(): void {
    void this.router.navigate(['/composicoes', 'novo']);
  }

  excluir(): void {
    const id = this.composicaoId();
    if (id === null || !confirm('Confirma a exclusão desta composição?')) return;
    this.composicoes.excluir(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.snack.open('Composição excluída.', 'OK', { duration: 3000 });
        void this.router.navigate(['/composicoes']);
      },
      error: () => this.snack.open('Falha ao excluir.', 'OK', { duration: 4000 }),
    });
  }

  private carregar(id: number): void {
    this.modo.set('edicao');
    this.composicaoId.set(id);
    this.carregando.set(true);
    this.composicoes.obter(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (c) => {
        this.idProduto.set(c.idProduto);
        this.itens.set((c.itens ?? []).map((i) => ({ idProduto: i.idProduto, peso: i.peso })));
        this.carregando.set(false);
      },
      error: () => {
        this.carregando.set(false);
        this.snack.open('Composição não encontrada.', 'OK', { duration: 4000 });
      },
    });
  }

  private extrairErros(err: HttpErrorResponse): string[] {
    const corpo = err.error;
    if (corpo?.erros && Array.isArray(corpo.erros)) return corpo.erros;
    if (corpo?.errors && typeof corpo.errors === 'object') {
      return Object.values(corpo.errors as Record<string, string[]>).flat();
    }
    return ['Não foi possível salvar a composição.'];
  }
}
