import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CurrencyPipe } from '@angular/common';
import { ContabilService, PlanoContaNo } from '../../core/contabil.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';

/** Plano de contas hierárquico (árvore por prefixo do Código) com saldo consolidado. */
@Component({
  selector: 'app-plano-arvore',
  imports: [CurrencyPipe, SgePageHeaderComponent],
  template: `
    <sge-page-header titulo="Plano de Contas (hierárquico)" icone="account_tree" />
    <div class="pa">
      @if (nos(); as ns) {
        <table class="grade">
          <thead><tr><th>Código</th><th>Conta</th><th class="n">Saldo consolidado</th></tr></thead>
          <tbody>
            @for (n of ns; track n.idConta) {
              <tr [class.sint]="n.idNatureza === 1">
                <td>{{ n.codigo }}</td>
                <td [style.padding-left.px]="12 + n.nivel * 18">
                  @if (n.idNatureza === 1) { <strong>{{ n.descricao }}</strong> } @else { {{ n.descricao }} }
                </td>
                <td class="n forte">{{ n.saldo | currency:'BRL':'symbol':'1.2-2' }}</td>
              </tr>
            } @empty { <tr><td colspan="3" class="vazio">Sem contas cadastradas.</td></tr> }
          </tbody>
        </table>
      }
    </div>
  `,
  styles: [`
    .pa { margin-top: 1rem; }
    .grade { width: 100%; border-collapse: collapse; font-size: .85rem; }
    .grade th, .grade td { text-align: left; padding: .3rem .6rem; border-bottom: 1px solid var(--sge-border-subtle); }
    .grade th { font-size: .8rem; color: var(--sge-text-secondary); font-weight: 600; background: var(--sge-table-head); }
    .grade th.n, .grade td.n { text-align: right; }
    .grade tr.sint { background: var(--sge-brand-soft); }
    .grade td.forte { font-weight: 600; color: var(--sge-brand); }
    .vazio { color: var(--sge-text-muted); font-style: italic; }
  `],
})
export class PlanoArvoreComponent {
  private readonly contabil = inject(ContabilService);
  private readonly destroyRef = inject(DestroyRef);
  readonly nos = signal<PlanoContaNo[] | null>(null);

  constructor() {
    const hoje = Math.floor(Date.now() / 1000);
    this.contabil.planoHierarquico(hoje).pipe(takeUntilDestroyed(this.destroyRef)).subscribe((n) => this.nos.set(n));
  }
}
