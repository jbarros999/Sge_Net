import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';

export interface ChequeLiquidarLoteDialogData {
  quantidade: number;
}

export interface ChequeLiquidarLoteValor {
  dataCompensacao: number;
}

@Component({
  selector: 'app-cheques-liquidar-lote-dialog',
  imports: [FormsModule, MatButtonModule, MatDialogModule, MatFormFieldModule, MatInputModule],
  template: `
    <h2 mat-dialog-title>Liquidar {{ data.quantidade }} cheque(s)</h2>
    <mat-dialog-content class="conteudo">
      <p>
        A baixa original já está contabilizada. Esta ação registra a data de compensação e altera
        o status para Descontado, sem criar um lançamento duplicado.
      </p>
      <mat-form-field appearance="outline">
        <mat-label>Data de compensação</mat-label>
        <input matInput type="date" [(ngModel)]="dataCompensacao" />
      </mat-form-field>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-stroked-button (click)="cancelar()">Cancelar</button>
      <button mat-flat-button class="sge-btn-brand" [disabled]="!dataCompensacao()" (click)="confirmar()">
        Liquidar
      </button>
    </mat-dialog-actions>
  `,
  styles: [`.conteudo { display: flex; flex-direction: column; gap: .5rem; min-width: min(390px, 85vw); }`],
})
export class ChequesLiquidarLoteDialogComponent {
  protected readonly data = inject<ChequeLiquidarLoteDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<ChequesLiquidarLoteDialogComponent>);
  readonly dataCompensacao = signal(this.hoje());

  confirmar(): void {
    const dataCompensacao = Math.floor(new Date(`${this.dataCompensacao()}T00:00:00`).getTime() / 1000);
    this.dialogRef.close({ dataCompensacao } satisfies ChequeLiquidarLoteValor);
  }

  cancelar(): void {
    this.dialogRef.close(undefined);
  }

  private hoje(): string {
    const data = new Date();
    return `${data.getFullYear()}-${String(data.getMonth() + 1).padStart(2, '0')}-${String(data.getDate()).padStart(2, '0')}`;
  }
}
