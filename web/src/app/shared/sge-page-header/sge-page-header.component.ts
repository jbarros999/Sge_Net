import { Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';

/**
 * Cabeçalho de página limpo (superfície clara, ícone em badge suave da marca e ações à direita).
 * Usado no topo de cada tela (lista e ficha).
 */
@Component({
  selector: 'sge-page-header',
  imports: [MatIconModule],
  template: `
    <header class="sge-page-header">
      @if (icone()) {
        <span class="sge-page-header__icone-wrap" aria-hidden="true">
          <mat-icon class="sge-page-header__icone">{{ icone() }}</mat-icon>
        </span>
      }
      <h1 class="sge-page-header__titulo">{{ titulo() }}</h1>
      <span class="sge-page-header__acoes"><ng-content /></span>
    </header>
  `,
  styles: [`
    .sge-page-header {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      background: var(--sge-surface);
      color: var(--sge-text);
      padding: 0.75rem 1.1rem;
      border: 1px solid var(--sge-border);
      border-radius: var(--sge-radius);
      box-shadow: var(--sge-shadow);
    }
    .sge-page-header__icone-wrap {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 36px;
      height: 36px;
      border-radius: var(--sge-radius-sm);
      background: var(--sge-brand-soft);
      color: var(--sge-brand);
      flex: 0 0 auto;
    }
    .sge-page-header__icone {
      width: 21px;
      height: 21px;
      font-size: 21px;
    }
    .sge-page-header__titulo {
      margin: 0;
      font-size: 1.15rem;
      font-weight: 600;
      letter-spacing: -0.01em;
    }
    .sge-page-header__acoes {
      margin-left: auto;
      display: flex;
      align-items: center;
      gap: 0.5rem;
    }
  `],
})
export class SgePageHeaderComponent {
  readonly titulo = input.required<string>();
  readonly icone = input<string>('');
}
