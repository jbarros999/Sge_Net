import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_SNACK_BAR_DATA, MatSnackBarRef } from '@angular/material/snack-bar';
import { MatIconModule } from '@angular/material/icon';

export interface PedidoConfirmacaoToastFalha {
  pedidoId: number;
  mensagens: string[];
}

export interface PedidoConfirmacaoToastData {
  titulo: string;
  resumo: string;
  falhas: PedidoConfirmacaoToastFalha[];
}

@Component({
  selector: 'app-pedido-confirmacao-toast',
  imports: [MatButtonModule, MatIconModule],
  template: `
    <section class="pedido-toast" role="alert" aria-live="assertive">
      <header class="pedido-toast__cabecalho">
        <span class="pedido-toast__icone"><mat-icon>inventory_2</mat-icon></span>
        <div class="pedido-toast__titulos">
          <h2>{{ data.titulo }}</h2>
          <p>{{ data.resumo }}</p>
        </div>
        <button mat-icon-button type="button" aria-label="Fechar aviso" (click)="fechar()">
          <mat-icon>close</mat-icon>
        </button>
      </header>

      <div class="pedido-toast__conteudo">
        @for (falha of data.falhas; track falha.pedidoId) {
          <section class="pedido-toast__pedido">
            @if (data.falhas.length > 1) {
              <h3>Pedido #{{ falha.pedidoId }}</h3>
            }
            <ul>
              @for (mensagem of falha.mensagens; track $index) {
                <li><mat-icon>warning_amber</mat-icon><span>{{ mensagem }}</span></li>
              }
            </ul>
          </section>
        }
      </div>
    </section>
  `,
  styles: `
    :host {
      display: block;
      width: 100%;
      color: var(--sge-text);
    }

    .pedido-toast {
      display: flex;
      max-height: min(68vh, 480px);
      flex-direction: column;
      overflow: hidden;
      background: var(--sge-surface);
    }

    .pedido-toast__cabecalho {
      display: flex;
      align-items: center;
      gap: 12px;
      padding: 16px 18px 14px;
      border-bottom: 1px solid var(--sge-border);
    }

    .pedido-toast__icone {
      display: grid;
      width: 40px;
      height: 40px;
      flex: 0 0 40px;
      place-items: center;
      border-radius: 12px;
      background: color-mix(in srgb, var(--sge-warning) 12%, white);
      color: var(--sge-warning);
    }

    .pedido-toast__titulos {
      min-width: 0;
      flex: 1;
    }

    h2, h3, p {
      margin: 0;
    }

    h2 {
      color: var(--sge-text);
      font-size: 15px;
      font-weight: 700;
      line-height: 1.35;
    }

    .pedido-toast__titulos p {
      margin-top: 3px;
      color: var(--sge-text-muted);
      font-size: 12px;
      line-height: 1.4;
    }

    .pedido-toast__conteudo {
      overflow-y: auto;
      padding: 10px 18px 14px;
    }

    .pedido-toast__pedido + .pedido-toast__pedido {
      margin-top: 10px;
      padding-top: 10px;
      border-top: 1px solid var(--sge-border);
    }

    h3 {
      margin-bottom: 6px;
      color: var(--sge-text-muted);
      font-size: 12px;
      font-weight: 700;
    }

    ul {
      display: grid;
      gap: 7px;
      margin: 0;
      padding: 0;
      list-style: none;
    }

    li {
      display: flex;
      align-items: flex-start;
      gap: 8px;
      color: var(--sge-text);
      font-size: 13px;
      line-height: 1.45;
    }

    li mat-icon {
      width: 17px;
      height: 17px;
      flex: 0 0 17px;
      margin-top: 1px;
      color: var(--sge-warning);
      font-size: 17px;
    }
  `,
})
export class PedidoConfirmacaoToastComponent {
  readonly data = inject<PedidoConfirmacaoToastData>(MAT_SNACK_BAR_DATA);
  private readonly snackRef = inject(MatSnackBarRef<PedidoConfirmacaoToastComponent>);

  fechar(): void {
    this.snackRef.dismiss();
  }
}
