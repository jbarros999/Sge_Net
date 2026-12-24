import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { SgeSelectBuscaComponent } from '../../shared/sge-select-busca/sge-select-busca.component';
import { SgeDecimalInputDirective } from '../../shared/sge-decimal-input.directive';
import { SgeEnterNextDirective } from '../../shared/sge-ficha/sge-enter-next.directive';

export interface NotaRefDialogData { numeroOriginal: number; }

/**
 * Diálogo para emitir uma nota REFERENCIADA (Complementar/Ajuste/Devolução) a partir da nota original.
 * Complementar/Ajuste exigem um valor; Devolução copia os itens da original (reverte estoque + estorna
 * financeiro no servidor) e usa um CFOP de devolução.
 */
@Component({
  selector: 'app-nota-referenciada-dialog',
  imports: [FormsModule, MatDialogModule, MatButtonModule, MatIconModule, MatFormFieldModule, MatInputModule, SgeSelectBuscaComponent, SgeDecimalInputDirective, SgeEnterNextDirective],
  template: `
    <h2 mat-dialog-title>Nota referenciada — sobre a NF nº {{ data.numeroOriginal }}</h2>
    <mat-dialog-content class="nr" sgeEnterNext>
      <sge-select-busca rotulo="Tipo" subscriptSizing="dynamic" [permitirLimpar]="false" [opcoes]="tiposOpcoes" [(ngModel)]="tipo" />

      @if (tipo() !== 'devolucao') {
        <mat-form-field appearance="outline" subscriptSizing="dynamic">
          <mat-label>Valor da nota</mat-label>
          <input matInput type="text" inputmode="decimal" sgeDecimalInput [(ngModel)]="valor" />
        </mat-form-field>
      } @else {
        <mat-form-field appearance="outline" subscriptSizing="dynamic">
          <mat-label>CFOP de devolução</mat-label>
          <input matInput [(ngModel)]="cfop" placeholder="1202" />
        </mat-form-field>
        <p class="dica">A devolução copia os itens da nota original, devolve a mercadoria ao estoque e estorna o título a receber da venda.</p>
      }

      <mat-form-field appearance="outline" subscriptSizing="dynamic">
        <mat-label>Observação</mat-label>
        <input matInput [(ngModel)]="observacao" />
      </mat-form-field>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-stroked-button (click)="cancelar()">Cancelar</button>
      <button mat-flat-button class="sge-btn-brand" [disabled]="!valido()" (click)="confirmar()">
        <mat-icon>note_add</mat-icon> Emitir
      </button>
    </mat-dialog-actions>
  `,
  styles: [`
    .nr { display: flex; flex-direction: column; gap: .6rem; min-width: min(440px, 88vw); padding-top: .5rem; }
    .dica { margin: 0; font-size: .82rem; color: var(--sge-text-secondary); }
  `],
})
export class NotaReferenciadaDialogComponent {
  protected readonly data = inject<NotaRefDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<NotaReferenciadaDialogComponent>);

  protected readonly tiposOpcoes = [
    { id: 'complementar', descricao: 'Complementar (valor/imposto)' },
    { id: 'ajuste', descricao: 'Ajuste (sem produtos)' },
    { id: 'devolucao', descricao: 'Devolução (reverte estoque + financeiro)' },
  ];

  readonly tipo = signal('complementar');
  readonly valor = signal<number | null>(null);
  readonly cfop = signal('1202');
  readonly observacao = signal('');

  readonly valido = computed(() => this.tipo() === 'devolucao' || (Number(this.valor()) || 0) > 0);

  confirmar(): void {
    this.dialogRef.close({
      tipo: this.tipo(),
      valor: this.tipo() === 'devolucao' ? 0 : (Number(this.valor()) || 0),
      cfop: this.tipo() === 'devolucao' ? this.cfop().trim() : '',
      observacao: this.observacao(),
    });
  }
  cancelar(): void { this.dialogRef.close(undefined); }
}
