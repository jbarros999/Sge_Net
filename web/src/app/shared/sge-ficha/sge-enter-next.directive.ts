import { Directive, ElementRef, DestroyRef, inject } from '@angular/core';

/**
 * Réplica do funOBJKeyPress do SGe (VB6): [ENTER] avança para o próximo campo em vez de
 * submeter/abrir. Cobre inputs, selects do Material (mat-select), textareas e autocomplete —
 * o fluxo do operador é todo por teclado, campo a campo (correntista → natureza → ...).
 *
 * Escuta em **capture** para interceptar o ENTER ANTES do mat-select abrir o painel.
 * Não intercepta quando: é textarea (preserva quebra de linha); um painel de autocomplete OU
 * de select está aberto (o ENTER ali pertence à escolha da opção); ou o foco está num botão.
 */
@Directive({
  selector: '[sgeEnterNext]',
})
export class SgeEnterNextDirective {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  private static readonly SELETOR_FOCAVEL =
    'input:not([disabled]):not([type=hidden]):not([readonly]), ' +
    'select:not([disabled]):not([aria-disabled=true]):not([readonly]), ' +
    'textarea:not([disabled]):not([readonly]), ' +
    'mat-select:not([aria-disabled=true]), ' +
    'mat-checkbox:not([aria-disabled=true]), mat-slide-toggle:not([aria-disabled=true])';

  constructor() {
    const handler = (ev: KeyboardEvent) => this.onEnter(ev);
    // Capture: ganha do handler do mat-select (que abriria o painel no ENTER).
    this.host.nativeElement.addEventListener('keydown', handler, true);
    inject(DestroyRef).onDestroy(() => this.host.nativeElement.removeEventListener('keydown', handler, true));
  }

  private onEnter(ev: KeyboardEvent): void {
    if (ev.key !== 'Enter') return;

    const alvo = ev.target as HTMLElement;
    if (alvo instanceof HTMLTextAreaElement) return;        // quebra de linha
    if (alvo.closest('button, [role="button"], [data-sge-enter-action]')) return;

    // Painel aberto (autocomplete visível ou select): o ENTER confirma a opção; não navega.
    if (document.querySelector('.mat-mdc-autocomplete-panel.mat-mdc-autocomplete-visible, .mat-mdc-select-panel')) return;

    ev.preventDefault();
    ev.stopPropagation();

    const focaveis = Array.from(
      this.host.nativeElement.querySelectorAll<HTMLElement>(SgeEnterNextDirective.SELETOR_FOCAVEL),
    ).filter((el) => el.offsetParent !== null
      && !el.closest('[aria-hidden=true]')
      && el.getAttribute('aria-readonly') !== 'true');

    // O alvo pode ser um filho do controle (ex.: input interno do mat-select) — sobe até o focável.
    const controle = focaveis.includes(alvo) ? alvo : focaveis.find((el) => el.contains(alvo)) ?? alvo;
    const indice = focaveis.indexOf(controle);
    const proximo = focaveis[indice + 1];
    if (proximo) {
      proximo.focus();
      if (proximo instanceof HTMLInputElement) proximo.select();
    }
  }
}
