import { Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';

export interface ConfirmDialogData {
  titulo: string;
  mensagem: string;
  /** Rótulo do botão de confirmação. Default: 'Confirmar'. */
  confirmar?: string;
  /** Ícone do botão de confirmação. */
  icone?: string;
}

/** Diálogo de confirmação genérico (ex.: inativação). Fecha com true (confirmar) ou false. */
@Component({
  selector: 'sge-confirm-dialog',
  imports: [MatDialogModule, MatButtonModule, MatIconModule],
  template: `
    <h2 mat-dialog-title>{{ data.titulo }}</h2>
    <mat-dialog-content>{{ data.mensagem }}</mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button [mat-dialog-close]="false">Cancelar</button>
      <button mat-flat-button class="sge-btn-brand" [mat-dialog-close]="true">
        @if (data.icone) { <mat-icon>{{ data.icone }}</mat-icon> }
        {{ data.confirmar ?? 'Confirmar' }}
      </button>
    </mat-dialog-actions>
  `,
})
export class ConfirmDialogComponent {
  readonly data = inject<ConfirmDialogData>(MAT_DIALOG_DATA);
}
