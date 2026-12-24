import { Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';

/**
 * Cabeçalho de página — faixa nas cores da empresa (índigo escuro, texto branco)
 * com um ícone simples + título. Usado no topo de cada tela (lista e ficha).
 */
@Component({
  selector: 'sge-page-header',
  imports: [MatIconModule],
  template: `
    <header class="sge-page-header">
      @if (icone()) {
        <mat-icon class="sge-page-header__icone">{{ icone() }}</mat-icon>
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
      padding: 0.85rem 1.15rem;
      border: 1px solid var(--sge-border);
      border-radius: var(--sge-radius);
      box-shadow: var(--sge-shadow);
    }
    .sge-page-header__icone {
      width: 26px; height: 26px; font-size: 26px;
      color: var(--sge-brand);
    }
    .sge-page-header__titulo {
      margin: 0;
      font-size: 1.25rem;
      font-weight: 500;
      letter-spacing: .3px;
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
