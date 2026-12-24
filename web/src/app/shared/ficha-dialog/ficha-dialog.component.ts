import { Component, inject, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { SgeFichaComponent } from '../sge-ficha/sge-ficha.component';
import { CampoFicha } from '../sge-ficha/sge-ficha.types';

export interface FichaDialogData {
  titulo: string;
  campos: CampoFicha[];
  modelo: Record<string, unknown>;
}

/**
 * Diálogo de edição de uma linha de grade-filho: hospeda o &lt;sge-ficha&gt; (sem barra própria)
 * e devolve os valores no OK. Reusa toda a renderização/[ENTER] da ficha genérica.
 */
@Component({
  selector: 'app-ficha-dialog',
  imports: [MatDialogModule, MatButtonModule, MatIconModule, SgeFichaComponent],
  template: `
    <h2 mat-dialog-title>{{ data.titulo }}</h2>
    <mat-dialog-content>
      <sge-ficha [config]="{ titulo: data.titulo, campos: data.campos }"
                 [modelo]="data.modelo" [mostrarAcoes]="false" />
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-stroked-button (click)="cancelar()">Cancelar</button>
      <button mat-flat-button class="sge-btn-brand" (click)="confirmar()">
        <mat-icon>check</mat-icon> OK
      </button>
    </mat-dialog-actions>
  `,
  styles: [`mat-dialog-content { min-width: min(560px, 80vw); padding-top: .5rem; }`],
})
export class FichaDialogComponent {
  protected readonly data = inject<FichaDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<FichaDialogComponent>);
  private readonly ficha = viewChild.required(SgeFichaComponent);

  confirmar(): void {
    this.dialogRef.close(this.ficha().form().getRawValue());
  }

  cancelar(): void {
    this.dialogRef.close(undefined);
  }
}
