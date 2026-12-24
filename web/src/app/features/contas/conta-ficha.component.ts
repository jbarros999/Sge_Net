import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { CurrencyPipe } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ItemLookup } from '../../core/models/item-lookup';
import { Baixa, Conta, ParcelaConta } from '../../core/models/conta';
import { AuthService } from '../../core/auth.service';
import { LookupsService } from '../../core/lookups.service';
import { ContasService } from '../../core/contas.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';
import { BaixaDialogComponent, BaixaDialogData } from './baixa-dialog.component';

/** Ficha de uma conta a receber/pagar: título + parcelas + baixa. */
@Component({
  selector: 'app-conta-ficha',
  imports: [
    RouterLink, CurrencyPipe, SgePageHeaderComponent,
    MatIconModule, MatButtonModule, MatProgressBarModule, MatTooltipModule,
  ],
  template: `
    <sge-page-header [titulo]="tipo === 'pagar' ? 'Conta a Pagar' : 'Conta a Receber'"
                     [icone]="tipo === 'pagar' ? 'payments' : 'request_quote'">
      <a mat-icon-button [routerLink]="basePath" matTooltip="Voltar"><mat-icon>arrow_back</mat-icon></a>
    </sge-page-header>

    <div class="cta">
      @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }
      @if (conta(); as c) {
        <div class="cta__cab">
          <span><b>{{ c.correntistaNome }}</b></span>
          <span>Documento: {{ c.documento || '—' }}</span>
          <span>Pedido: {{ c.idPedido }}</span>
          <span>Total: <b>{{ c.valor | currency:'BRL' }}</b></span>
          <span class="cta__status">{{ c.statusDescricao }}</span>
        </div>

        <table class="cta__tab">
          <thead><tr>
            <th class="r">Parc.</th><th>Vencimento</th><th class="r">Valor</th><th class="r">Pago</th>
            <th class="r">Pendente</th><th>Situação</th><th></th>
          </tr></thead>
          <tbody>
            @for (p of c.parcelas; track p.id) {
              <tr [class.cta__paga]="p.pago">
                <td class="r">{{ p.parcela }}</td>
                <td>{{ formatarData(p.dataVencto) }}</td>
                <td class="r">{{ p.valorPagar | currency:'BRL' }}</td>
                <td class="r">{{ p.valorPago | currency:'BRL' }}</td>
                <td class="r">{{ p.valorPendente | currency:'BRL' }}</td>
                <td>{{ p.pago ? 'Quitada' : 'Em aberto' }}</td>
                <td class="r">
                  @if (!p.pago && auth.podeAlterar(rotina)) {
                    <button mat-stroked-button (click)="baixar(p)"><mat-icon>price_check</mat-icon> Baixar</button>
                  }
                </td>
              </tr>
              @for (b of p.baixas; track b.id) {
                <tr class="cta__baixa">
                  <td></td>
                  <td>↳ {{ formatarData(b.dataPagto) }}</td>
                  <td class="r">{{ b.valorPago | currency:'BRL' }}</td>
                  <td class="r" colspan="3">
                    @if (b.desconto) { <span>desc {{ b.desconto | currency:'BRL' }}</span> }
                    @if (b.juros) { <span>· juros {{ b.juros | currency:'BRL' }}</span> }
                    @if (b.devolucao) { <span>· dev {{ b.devolucao | currency:'BRL' }}</span> }
                    @if (b.numeroCheque) { <span>· cheque nº {{ b.numeroCheque }}</span> }
                  </td>
                  <td class="r">
                    @if (auth.podeAlterar(rotina)) {
                      <button mat-icon-button color="warn" matTooltip="Estornar baixa" (click)="estornar(b)">
                        <mat-icon>undo</mat-icon>
                      </button>
                    }
                  </td>
                </tr>
              }
            }
          </tbody>
        </table>
      }
      <div class="cta__acoes">
        <button mat-stroked-button [routerLink]="basePath"><mat-icon>arrow_back</mat-icon> Voltar à lista</button>
        @if (conta(); as c) {
          @if (cancelavel(c) && auth.podeExcluir(rotina)) {
            <button mat-stroked-button color="warn" (click)="cancelarTitulo(c)">
              <mat-icon>cancel</mat-icon> Cancelar título
            </button>
          }
        }
      </div>
    </div>
  `,
  styles: [`
    .cta { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .cta__acoes { display: flex; gap: .5rem; flex-wrap: wrap; }
    .cta__cab { display: flex; gap: 1.5rem; flex-wrap: wrap; align-items: center; padding: .75rem 1rem;
                background: var(--sge-brand-soft); border-radius: 8px; }
    .cta__status { margin-left: auto; font-weight: 600; color: var(--sge-brand); }
    .cta__tab { width: 100%; border-collapse: collapse; font-size: .85rem; }
    .cta__tab th, .cta__tab td { padding: .2rem .6rem; border-bottom: 1px solid var(--sge-border-subtle); }
    .cta__tab th { color: var(--sge-text-secondary); font-size: .78rem; font-weight: 600; background: var(--sge-table-head); }
    .cta__tab tbody tr:nth-child(even) { background: var(--sge-zebra); }
    .cta__tab .r { text-align: right; }
    .cta__paga td { color: var(--sge-text-muted); }
    .cta__baixa td { background: #fafbff; font-size: .8rem; color: var(--sge-text-secondary); padding-top: 0; padding-bottom: 0; }
    .cta__baixa .mat-mdc-icon-button { width: 30px; height: 30px; padding: 3px; --mdc-icon-button-state-layer-size: 30px; }
  `],
})
export class ContaFichaComponent {
  private readonly contas = inject(ContasService);
  private readonly lookups = inject(LookupsService);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snack = inject(MatSnackBar);
  private readonly dialog = inject(MatDialog);
  protected readonly auth = inject(AuthService);

  protected readonly tipo = (this.rota.snapshot.data['tipo'] as string) ?? 'receber';
  protected readonly rotina = this.tipo === 'pagar' ? 18 : 19;
  protected readonly basePath = this.tipo === 'pagar' ? '/contas-pagar' : '/contas-receber';

  readonly conta = signal<Conta | null>(null);
  readonly carregando = signal(false);
  private readonly formas = signal<ItemLookup[]>([]);
  private readonly transacoesLk = signal<ItemLookup[]>([]);
  private readonly contasLk = signal<ItemLookup[]>([]);
  private readonly bancosLk = signal<ItemLookup[]>([]);

  constructor() {
    this.lookups.formasPagamento().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((f) => this.formas.set(f));
    this.lookups.transacoesContabeis().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((t) => this.transacoesLk.set(t));
    this.lookups.contasContabeis(true).pipe(takeUntilDestroyed(this.destroyRef)).subscribe((c) => this.contasLk.set(c));
    this.lookups.bancos().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((b) => this.bancosLk.set(b));
    this.rota.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((pm) => {
      const id = Number(pm.get('id'));
      if (id) this.carregar(id);
    });
  }

  formatarData(seg: number): string {
    return seg > 0 ? new Date(seg * 1000).toLocaleDateString('pt-BR') : '—';
  }

  baixar(p: ParcelaConta): void {
    this.dialog.open(BaixaDialogComponent, {
      data: {
        valorPendente: p.valorPendente, formas: this.formas(),
        transacoes: this.transacoesLk(), contas: this.contasLk(), bancos: this.bancosLk(),
      } satisfies BaixaDialogData,
    }).afterClosed().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((dados) => {
      if (!dados) return;
      this.contas.baixar(this.tipo, p.id, dados).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: () => { this.snack.open('Baixa registrada.', 'OK', { duration: 3000 }); this.carregar(this.conta()!.id); },
        error: (err: HttpErrorResponse) => {
          const erros = err.error?.erros as string[] | undefined;
          this.snack.open(erros?.length ? erros.join(' ') : 'Falha ao baixar.', 'OK', { duration: 6000 });
        },
      });
    });
  }

  /** Título cancelável = pendente (sem baixas). 31 = receber pendente, 27 = pagar pendente. */
  cancelavel(c: Conta): boolean {
    return c.idStatus === (this.tipo === 'pagar' ? 27 : 31);
  }

  cancelarTitulo(c: Conta): void {
    if (!confirm('Cancelar este título? O status passará para Cancelada.')) return;
    this.contas.cancelarTitulo(this.tipo, c.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.snack.open('Título cancelado.', 'OK', { duration: 3000 }); this.carregar(c.id); },
      error: (err: HttpErrorResponse) => {
        const erros = err.error?.erros as string[] | undefined;
        this.snack.open(erros?.length ? erros.join(' ') : 'Não foi possível cancelar.', 'OK', { duration: 5000 });
      },
    });
  }

  estornar(b: Baixa): void {
    if (!confirm('Estornar esta baixa? Os lançamentos contábeis dela serão apagados e o saldo da parcela recalculado.')) return;
    this.contas.estornarBaixa(this.tipo, b.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.snack.open('Baixa estornada.', 'OK', { duration: 3000 }); this.carregar(this.conta()!.id); },
      error: () => this.snack.open('Não foi possível estornar a baixa.', 'OK', { duration: 4000 }),
    });
  }

  private carregar(id: number): void {
    this.carregando.set(true);
    this.contas.obter(this.tipo, id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (c) => { this.conta.set(c); this.carregando.set(false); },
      error: () => { this.carregando.set(false); this.snack.open('Conta não encontrada.', 'OK', { duration: 4000 }); },
    });
  }
}
