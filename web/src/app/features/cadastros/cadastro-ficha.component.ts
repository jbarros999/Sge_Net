import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Observable, forkJoin, of } from 'rxjs';
import { ItemLookup } from '../../core/models/item-lookup';
import { AuthService } from '../../core/auth.service';
import { CadastroService } from '../../core/cadastro.service';
import { LookupsService } from '../../core/lookups.service';
import { SgeFichaComponent } from '../../shared/sge-ficha/sge-ficha.component';
import { FichaConfig } from '../../shared/sge-ficha/sge-ficha.types';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';
import { CadastroDef, obterCadastro } from './cadastro-registry';

/** Ficha genérica de cadastro auxiliar (criar/editar) — config por tabela via registro. */
@Component({
  selector: 'app-cadastro-ficha',
  imports: [
    RouterLink, SgeFichaComponent, SgePageHeaderComponent,
    MatIconModule, MatButtonModule, MatProgressBarModule, MatTooltipModule,
  ],
  template: `
    <sge-page-header [titulo]="(modo() === 'novo' ? 'Novo: ' : '') + def.titulo" [icone]="def.icone">
      <a mat-icon-button [routerLink]="['/tabelas', def.slug]" aria-label="Voltar à lista" matTooltip="Voltar">
        <mat-icon>arrow_back</mat-icon>
      </a>
    </sge-page-header>

    <div class="ficha-page">
      @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }
      @if (fichaConfig(); as cfg) {
        @if (modelo(); as m) {
          <sge-ficha [config]="cfg" [modelo]="m" [erros]="erros()" [salvando]="salvando()"
                     [podeSalvar]="podeSalvar()" (salvar)="onSalvar($event)">
            <button acoes mat-stroked-button [routerLink]="['/tabelas', def.slug]">
              <mat-icon>arrow_back</mat-icon> Voltar à lista
            </button>
            @if (auth.podeIncluir(def.idRotina)) {
              <button acoes mat-stroked-button (click)="novo()">
                <mat-icon>add</mat-icon> Novo
              </button>
            }
          </sge-ficha>
        }
      }
    </div>
  `,
  styles: [`.ficha-page { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }`],
})
export class CadastroFichaComponent {
  private readonly cadastros = inject(CadastroService);
  private readonly lookups = inject(LookupsService);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snack = inject(MatSnackBar);
  protected readonly auth = inject(AuthService);

  protected readonly def: CadastroDef = obterCadastro(this.rota.snapshot.data['tipo'])!;

  /** Salvar = Incluir (novo) / Alterar (edição). def.idRotina ausente → liberado. */
  podeSalvar(): boolean {
    return this.modo() === 'novo' ? this.auth.podeIncluir(this.def.idRotina) : this.auth.podeAlterar(this.def.idRotina);
  }

  readonly fichaConfig = signal<FichaConfig | null>(null);
  readonly modelo = signal<Record<string, unknown> | null>(null);
  readonly modo = signal<'novo' | 'edicao'>('novo');
  readonly itemId = signal<number | null>(null);
  readonly carregando = signal(false);
  readonly salvando = signal(false);
  readonly erros = signal<string[]>([]);

  constructor() {
    // Carrega lookups referenciados pelos campos (ex.: rotinas) e monta a config.
    this.carregarLookups()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((opcoes) => this.fichaConfig.set(this.montarConfig(opcoes)));

    this.rota.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((pm) => {
      this.erros.set([]);
      const idStr = pm.get('id');
      if (!idStr) {
        this.modo.set('novo');
        this.itemId.set(null);
        this.modelo.set({});
        return;
      }
      this.carregar(Number(idStr));
    });
  }

  onSalvar(valores: Record<string, unknown>): void {
    this.erros.set([]);
    this.salvando.set(true);
    const req = this.modo() === 'novo'
      ? this.cadastros.criar(this.def.endpoint, valores)
      : this.cadastros.atualizar(this.def.endpoint, this.itemId()!, valores);

    req.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (item) => {
        this.salvando.set(false);
        this.snack.open('Registro salvo.', 'OK', { duration: 3000 });
        const id = Number(item['id']);
        if (this.modo() === 'novo') {
          void this.router.navigate(['/tabelas', this.def.slug, id]);
        } else {
          this.carregar(id);
        }
      },
      error: (err: HttpErrorResponse) => {
        this.salvando.set(false);
        this.erros.set(this.extrairErros(err));
      },
    });
  }

  novo(): void {
    void this.router.navigate(['/tabelas', this.def.slug, 'novo']);
  }

  private carregar(id: number): void {
    this.modo.set('edicao');
    this.itemId.set(id);
    this.carregando.set(true);
    this.modelo.set(null);
    this.cadastros.obter(this.def.endpoint, id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (item) => { this.modelo.set(item); this.carregando.set(false); },
      error: () => { this.carregando.set(false); this.snack.open('Registro não encontrado.', 'OK', { duration: 4000 }); },
    });
  }

  /** Carrega as fontes de lookup citadas nos campos. Hoje só 'rotinas'. */
  private carregarLookups(): Observable<Record<string, ItemLookup[]>> {
    const chaves = [...new Set(this.def.campos.map((c) => c.lookup).filter((k): k is string => !!k))];
    if (chaves.length === 0) return of({});
    const fontes: Record<string, Observable<ItemLookup[]>> = {
      rotinas: this.lookups.rotinas(),
      status: this.lookups.status(),
      'contas-contabeis': this.lookups.contasContabeis(),
      'contas-analiticas': this.lookups.contasContabeis(true),
      'contas-referenciais': this.lookups.contasReferenciais(),
    };
    const pedido: Record<string, Observable<ItemLookup[]>> = {};
    for (const k of chaves) if (fontes[k]) pedido[k] = fontes[k];
    return Object.keys(pedido).length ? forkJoin(pedido) : of({});
  }

  private montarConfig(opcoes: Record<string, ItemLookup[]>): FichaConfig {
    const campos = this.def.campos.map((c) =>
      c.lookup && opcoes[c.lookup] ? { ...c, opcoes: opcoes[c.lookup] } : c);
    return { titulo: this.def.titulo, campos };
  }

  private extrairErros(err: HttpErrorResponse): string[] {
    const corpo = err.error;
    if (corpo?.erros && Array.isArray(corpo.erros)) return corpo.erros;
    if (corpo?.errors && typeof corpo.errors === 'object') {
      return Object.values(corpo.errors as Record<string, string[]>).flat();
    }
    return ['Não foi possível salvar o registro.'];
  }
}
