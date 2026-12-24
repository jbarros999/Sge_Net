import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { DashboardResumo, DashboardService } from '../../core/dashboard.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';

/**
 * Área de Trabalho (home) — tela NOVA (o legado não tinha dashboard; rotina 36 era só um cadastro).
 * Agrega dados reais: contas a receber/pagar a vencer, cheques pendentes, estoque crítico e
 * vendas/produção do mês. Cada card navega para a tela de origem.
 */
@Component({
  selector: 'app-dashboard',
  imports: [
    CurrencyPipe, DecimalPipe, RouterLink, SgePageHeaderComponent,
    MatButtonModule, MatIconModule, MatProgressBarModule,
  ],
  template: `
    <sge-page-header titulo="Área de Trabalho" icone="dashboard">
      <button mat-stroked-button (click)="carregar()" [disabled]="carregando()">
        <mat-icon>refresh</mat-icon> Atualizar
      </button>
    </sge-page-header>

    @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }
    @if (erro()) { <p class="erro">{{ erro() }}</p> }

    @if (dados(); as d) {
      <div class="grid">
        <!-- Contas a Receber -->
        @if (d.receber; as receber) {
        <a class="card receber" routerLink="/contas-receber">
          <div class="card__top"><mat-icon>request_quote</mat-icon><span>A Receber em aberto</span></div>
          <div class="card__big">{{ receber.abertoTotal | currency:'BRL':'symbol':'1.2-2' }}</div>
          <div class="card__sub">{{ receber.abertoQtd }} título(s)</div>
          <ul class="bk">
            <li class="alerta"><span>Vencido</span><b>{{ receber.vencidoValor | currency:'BRL':'symbol':'1.2-2' }} · {{ receber.vencidoQtd }}</b></li>
            <li><span>Vence hoje</span><b>{{ receber.hojeValor | currency:'BRL':'symbol':'1.2-2' }} · {{ receber.hojeQtd }}</b></li>
            <li><span>Próx. 7 dias</span><b>{{ receber.prox7Valor | currency:'BRL':'symbol':'1.2-2' }} · {{ receber.prox7Qtd }}</b></li>
            <li><span>Próx. 30 dias</span><b>{{ receber.prox30Valor | currency:'BRL':'symbol':'1.2-2' }} · {{ receber.prox30Qtd }}</b></li>
          </ul>
        </a>
        }

        <!-- Contas a Pagar -->
        @if (d.pagar; as pagar) {
        <a class="card pagar" routerLink="/contas-pagar">
          <div class="card__top"><mat-icon>payments</mat-icon><span>A Pagar em aberto</span></div>
          <div class="card__big">{{ pagar.abertoTotal | currency:'BRL':'symbol':'1.2-2' }}</div>
          <div class="card__sub">{{ pagar.abertoQtd }} título(s)</div>
          <ul class="bk">
            <li class="alerta"><span>Vencido</span><b>{{ pagar.vencidoValor | currency:'BRL':'symbol':'1.2-2' }} · {{ pagar.vencidoQtd }}</b></li>
            <li><span>Vence hoje</span><b>{{ pagar.hojeValor | currency:'BRL':'symbol':'1.2-2' }} · {{ pagar.hojeQtd }}</b></li>
            <li><span>Próx. 7 dias</span><b>{{ pagar.prox7Valor | currency:'BRL':'symbol':'1.2-2' }} · {{ pagar.prox7Qtd }}</b></li>
            <li><span>Próx. 30 dias</span><b>{{ pagar.prox30Valor | currency:'BRL':'symbol':'1.2-2' }} · {{ pagar.prox30Qtd }}</b></li>
          </ul>
        </a>
        }

        <!-- Cheques -->
        @if (d.cheques; as cheques) {
        <a class="card cheques" routerLink="/cheques">
          <div class="card__top"><mat-icon>account_balance_wallet</mat-icon><span>Cheques pendentes</span></div>
          <div class="card__big">{{ cheques.pendentesValor | currency:'BRL':'symbol':'1.2-2' }}</div>
          <div class="card__sub">{{ cheques.pendentesQtd }} cheque(s) a compensar</div>
          <ul class="bk">
            <li class="alerta"><span>Vencidos</span><b>{{ cheques.vencidosValor | currency:'BRL':'symbol':'1.2-2' }} · {{ cheques.vencidosQtd }}</b></li>
            <li><span>Próx. 30 dias</span><b>{{ cheques.prox30Valor | currency:'BRL':'symbol':'1.2-2' }} · {{ cheques.prox30Qtd }}</b></li>
          </ul>
        </a>
        }

        <!-- Vendas / Produção -->
        @if (d.vendas; as vendas) {
        <a class="card vendas" routerLink="/pedidos-saida">
          <div class="card__top"><mat-icon>trending_up</mat-icon><span>Vendas &amp; Produção</span></div>
          <div class="card__big">{{ vendas.abertosValor | currency:'BRL':'symbol':'1.2-2' }}</div>
          <div class="card__sub">{{ vendas.abertosQtd }} pedido(s) em aberto</div>
          <ul class="bk">
            <li><span>Faturado em {{ d.mesReferencia }}</span><b>{{ vendas.faturadosMesValor | currency:'BRL':'symbol':'1.2-2' }} · {{ vendas.faturadosMesQtd }}</b></li>
            <li><span>Pedidos no mês</span><b>{{ vendas.pedidosMesQtd }}</b></li>
            <li><span>Lotes no mês</span><b>{{ vendas.lotesMesValor | currency:'BRL':'symbol':'1.2-2' }} · {{ vendas.lotesMesQtd }}</b></li>
            <li><span>Lotes em aberto</span><b>{{ vendas.lotesAbertosQtd }}</b></li>
          </ul>
        </a>
        }

        <!-- Estoque crítico (largo) -->
        @if (d.estoque; as estoque) {
        <a class="card estoque larga" routerLink="/relatorios/estoque-posicao">
          <div class="card__top"><mat-icon>inventory_2</mat-icon><span>Estoque crítico</span></div>
          <div class="estoque__resumo">
            <div><b class="alerta">{{ estoque.negativos }}</b><span>negativos</span></div>
            <div><b>{{ estoque.zerados }}</b><span>estoque zerado</span></div>
            <div><b>{{ estoque.abaixoMinimo }}</b><span>abaixo do mínimo</span></div>
            <div><b>{{ estoque.valorPosicao | currency:'BRL':'symbol':'1.2-2' }}</b><span>valor da posição</span></div>
          </div>
          @if (estoque.itens.length) {
            <table class="mini">
              <thead><tr><th>Código</th><th>Produto</th><th class="n">Saldo</th></tr></thead>
              <tbody>
                @for (it of estoque.itens; track it.codigo) {
                  <tr><td>{{ it.codigo }}</td><td>{{ it.descricao }}</td>
                      <td class="n" [class.alerta]="it.saldo < 0">{{ it.saldo | number:'1.2-2' }}</td></tr>
                }
              </tbody>
            </table>
          } @else { <p class="vazio">Sem produtos críticos.</p> }
        </a>
        }
      </div>

      @if (!d.receber && !d.pagar && !d.cheques && !d.vendas && !d.estoque) {
        <p class="vazio">Você não tem acesso a nenhum indicador da Área de Trabalho.</p>
      }
    }
  `,
  styles: [`
    :host { display: block; }
    .erro { color: #c62828; padding: .5rem 1rem; }
    .grid {
      display: grid; gap: 1rem; padding: 1rem;
      grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
    }
    .card {
      display: block; text-decoration: none; color: inherit; background: #fff;
      border: 1px solid #e6e8f0; border-left: 4px solid #9aa0b4; border-radius: 8px;
      padding: .9rem 1rem; transition: box-shadow .15s, transform .15s;
    }
    .card:hover { box-shadow: 0 4px 14px rgba(40,50,90,.12); transform: translateY(-2px); }
    .card.larga { grid-column: 1 / -1; }
    .receber { border-left-color: #2e7d32; }
    .pagar   { border-left-color: #c62828; }
    .cheques { border-left-color: #1565c0; }
    .vendas  { border-left-color: #6a1b9a; }
    .estoque { border-left-color: #e65100; }
    .card__top { display: flex; align-items: center; gap: .4rem; color: #555; font-size: .82rem; font-weight: 600; text-transform: uppercase; letter-spacing: .02em; }
    .card__top mat-icon { font-size: 20px; width: 20px; height: 20px; }
    .card__big { font-size: 1.6rem; font-weight: 700; margin: .35rem 0 .1rem; color: #1f2533; }
    .card__sub { font-size: .82rem; color: #777; margin-bottom: .5rem; }
    .bk { list-style: none; margin: 0; padding: .4rem 0 0; border-top: 1px dashed #eceef5; }
    .bk li { display: flex; justify-content: space-between; padding: .18rem 0; font-size: .84rem; }
    .bk li span { color: #666; }
    .bk li b { color: #1f2533; }
    .alerta, .bk li.alerta b { color: #c62828 !important; }
    .estoque__resumo { display: flex; gap: 1.6rem; margin: .5rem 0 .6rem; }
    .estoque__resumo div { display: flex; flex-direction: column; }
    .estoque__resumo b { font-size: 1.3rem; font-weight: 700; color: #1f2533; }
    .estoque__resumo span { font-size: .78rem; color: #777; }
    table.mini { width: 100%; border-collapse: collapse; font-size: .84rem; }
    table.mini th { text-align: left; background: var(--sge-table-head); font-weight: 600; padding: 2px 12px; height: 30px; }
    table.mini th.n, table.mini td.n { text-align: right; }
    table.mini td { padding: 2px 12px; height: 28px; border-bottom: 1px solid var(--sge-border-subtle); }
    table.mini tbody tr:nth-child(even) { background: var(--sge-zebra); }
    .vazio { color: #999; padding: .6rem; font-size: .85rem; }
  `],
})
export class DashboardComponent {
  private readonly service = inject(DashboardService);
  private readonly destroyRef = inject(DestroyRef);

  readonly dados = signal<DashboardResumo | null>(null);
  readonly carregando = signal(false);
  readonly erro = signal('');

  constructor() { this.carregar(); }

  carregar(): void {
    this.carregando.set(true);
    this.erro.set('');
    this.service.resumo().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (d) => { this.dados.set(d); this.carregando.set(false); },
      error: () => { this.erro.set('Não foi possível carregar a Área de Trabalho.'); this.carregando.set(false); },
    });
  }
}
