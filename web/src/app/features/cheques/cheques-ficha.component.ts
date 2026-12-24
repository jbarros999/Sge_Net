import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { forkJoin } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ItemLookup } from '../../core/models/item-lookup';
import { AuthService } from '../../core/auth.service';
import { LookupsService } from '../../core/lookups.service';
import { ChequesService } from '../../core/cheques.service';
import { SgeFichaComponent } from '../../shared/sge-ficha/sge-ficha.component';
import { FichaConfig } from '../../shared/sge-ficha/sge-ficha.types';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';

const ROTINA = 75;

/** Ficha de Cheque (controle por status — rotina 75). Reusa o &lt;sge-ficha&gt; (com campos do tipo 'data'). */
@Component({
  selector: 'app-cheques-ficha',
  imports: [
    RouterLink, SgeFichaComponent, SgePageHeaderComponent,
    MatIconModule, MatButtonModule, MatProgressBarModule, MatTooltipModule,
  ],
  template: `
    <sge-page-header [titulo]="modo() === 'novo' ? 'Novo cheque' : 'Cheque'" icone="request_quote">
      <a mat-icon-button routerLink="/cheques" aria-label="Voltar à lista" matTooltip="Voltar"><mat-icon>arrow_back</mat-icon></a>
    </sge-page-header>

    <div class="ficha-page">
      @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }
      @if (config(); as cfg) {
        @if (modelo(); as m) {
          <sge-ficha [config]="cfg" [modelo]="m" [erros]="erros()" [salvando]="salvando()"
                     [podeSalvar]="podeSalvar()" (salvar)="onSalvar($event)">
            @if (pedidoLink(); as link) {
              <a acoes mat-stroked-button [routerLink]="link">
                <mat-icon>open_in_new</mat-icon> Abrir pedido #{{ m['idPedido'] }}
              </a>
            }
            <button acoes mat-stroked-button routerLink="/cheques"><mat-icon>arrow_back</mat-icon> Voltar à lista</button>
            @if (auth.podeIncluir(rotina)) { <button acoes mat-stroked-button (click)="novo()"><mat-icon>add</mat-icon> Novo</button> }
          </sge-ficha>
        }
      }
    </div>
  `,
  styles: [`.ficha-page { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }`],
})
export class ChequesFichaComponent {
  private readonly cheques = inject(ChequesService);
  private readonly lookups = inject(LookupsService);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snack = inject(MatSnackBar);
  protected readonly auth = inject(AuthService);
  protected readonly rotina = ROTINA;

  readonly config = signal<FichaConfig | null>(null);
  readonly modelo = signal<Record<string, unknown> | null>(null);
  readonly modo = signal<'novo' | 'edicao'>('novo');
  readonly chequeId = signal<number | null>(null);
  readonly carregando = signal(false);
  readonly salvando = signal(false);
  readonly erros = signal<string[]>([]);

  podeSalvar(): boolean {
    return this.modo() === 'novo' ? this.auth.podeIncluir(this.rotina) : this.auth.podeAlterar(this.rotina);
  }

  pedidoLink(): string[] | null {
    const modelo = this.modelo();
    const id = Number(modelo?.['idPedido']);
    const tipo = modelo?.['tipoPedido'];
    if (id <= 0) return null;
    if (tipo === 'saida' && this.auth.podeAcessar(17)) return ['/pedidos-saida', String(id)];
    if (tipo === 'entrada' && this.auth.podeAcessar(53)) return ['/pedidos-entrada', String(id)];
    return null;
  }

  constructor() {
    forkJoin({ bancos: this.lookups.bancos(), status: this.lookups.statusRotina(75) })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((lk) => this.config.set(this.montarConfig(lk.bancos, lk.status)));

    this.rota.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((pm) => {
      this.erros.set([]);
      const idStr = pm.get('id');
      if (!idStr) {
        this.modo.set('novo'); this.chequeId.set(null);
        this.modelo.set({ idStatus: 14 }); // Pendente
        return;
      }
      this.carregar(Number(idStr));
    });
  }

  onSalvar(valores: Record<string, unknown>): void {
    this.erros.set([]); this.salvando.set(true);
    const req = this.modo() === 'novo' ? this.cheques.criar(valores) : this.cheques.atualizar(this.chequeId()!, valores);
    req.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (c) => {
        this.salvando.set(false); this.snack.open('Cheque salvo.', 'OK', { duration: 3000 });
        const id = Number(c['id']);
        if (this.modo() === 'novo') void this.router.navigate(['/cheques', id]); else this.carregar(id);
      },
      error: (err: HttpErrorResponse) => { this.salvando.set(false); this.erros.set(this.extrairErros(err)); },
    });
  }

  novo(): void { void this.router.navigate(['/cheques', 'novo']); }

  private carregar(id: number): void {
    this.modo.set('edicao'); this.chequeId.set(id); this.carregando.set(true); this.modelo.set(null);
    this.cheques.obter(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (c) => { this.modelo.set(c); this.carregando.set(false); },
      error: () => { this.carregando.set(false); this.snack.open('Cheque não encontrado.', 'OK', { duration: 4000 }); },
    });
  }

  private montarConfig(bancos: ItemLookup[], status: ItemLookup[]): FichaConfig {
    return {
      titulo: 'Cheque',
      campos: [
        { campo: 'idStatus', rotulo: 'Status', tipo: 'select', opcoes: status, largura: 2 },
        { campo: 'pedidoOrigem', rotulo: 'Pedido de origem', somenteLeitura: true, largura: 2 },
        { campo: 'numeroCheque', rotulo: 'Nº do cheque' },
        { campo: 'valor', rotulo: 'Valor', tipo: 'moeda' },
        { campo: 'idBanco', rotulo: 'Banco', tipo: 'select', opcoes: bancos, largura: 2 },
        { campo: 'agencia', rotulo: 'Agência' },
        { campo: 'conta', rotulo: 'Conta' },
        { campo: 'emitente', rotulo: 'Emitente', largura: 3 },
        { campo: 'dataEmissao', rotulo: 'Emissão', tipo: 'data' },
        { campo: 'dataVencimento', rotulo: 'Vencimento', tipo: 'data' },
        { campo: 'dataBomPara', rotulo: 'Bom para', tipo: 'data' },
        { campo: 'dataDeposito', rotulo: 'Depósito', tipo: 'data' },
        { campo: 'dataCompensacao', rotulo: 'Compensação', tipo: 'data' },
        { campo: 'dataDevolucao', rotulo: 'Devolução', tipo: 'data' },
        { campo: 'observacao', rotulo: 'Observação', tipo: 'textarea', largura: 4 },
      ],
    };
  }

  private extrairErros(err: HttpErrorResponse): string[] {
    const corpo = err.error;
    if (corpo?.erros && Array.isArray(corpo.erros)) return corpo.erros;
    if (corpo?.errors && typeof corpo.errors === 'object') return Object.values(corpo.errors as Record<string, string[]>).flat();
    return ['Não foi possível salvar o cheque.'];
  }
}
