import { Component, computed, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { SgeSelectBuscaComponent } from '../../shared/sge-select-busca/sge-select-busca.component';
import { SgeDecimalInputDirective } from '../../shared/sge-decimal-input.directive';
import { SgeEnterNextDirective } from '../../shared/sge-ficha/sge-enter-next.directive';
import { ItemLookup } from '../../core/models/item-lookup';

export interface BaixaDialogData {
  valorPendente: number;
  formas: ItemLookup[];
  transacoes: ItemLookup[];
  contas: ItemLookup[];
  bancos: ItemLookup[];
}

/**
 * Diálogo de baixa de parcela (fiel ao legado): pago + desconto + juros + devolução(+NF), data,
 * e a contabilização (transação + conta débito/crédito). Recebido = pago+desconto+devolução
 * (juros fora). A validação fina (saldo, NF, contas obrigatórias) é feita no servidor.
 */
@Component({
  selector: 'app-baixa-dialog',
  imports: [FormsModule, DecimalPipe, MatDialogModule, MatButtonModule, MatIconModule, MatFormFieldModule, MatInputModule, SgeSelectBuscaComponent, SgeDecimalInputDirective, SgeEnterNextDirective],
  template: `
    <h2 mat-dialog-title>Baixar parcela</h2>
    <mat-dialog-content class="bx" sgeEnterNext>
      <div class="row">
        <sge-select-busca rotulo="Forma de pagamento" subscriptSizing="dynamic" [opcoes]="data.formas" [(ngModel)]="idFormaPagto" />
        <mat-form-field appearance="outline" subscriptSizing="dynamic">
          <mat-label>Data</mat-label>
          <input matInput type="date" [(ngModel)]="data_" />
        </mat-form-field>
      </div>

      @if (ehCheque()) {
        <div class="row">
          <sge-select-busca rotulo="Banco" subscriptSizing="dynamic" [opcoes]="data.bancos" [(ngModel)]="idBanco" />
          <mat-form-field appearance="outline" subscriptSizing="dynamic">
            <mat-label>Nº do cheque</mat-label>
            <input matInput [(ngModel)]="numeroCheque" />
          </mat-form-field>
          <mat-form-field appearance="outline" subscriptSizing="dynamic">
            <mat-label>Bom para</mat-label>
            <input matInput type="date" [(ngModel)]="bomPara_" />
          </mat-form-field>
        </div>
      }

      <div class="row">
        <mat-form-field appearance="outline" subscriptSizing="dynamic">
          <mat-label>Valor pago</mat-label>
          <input matInput type="text" inputmode="decimal" sgeDecimalInput [(ngModel)]="valor" />
        </mat-form-field>
        <mat-form-field appearance="outline" subscriptSizing="dynamic">
          <mat-label>Desconto</mat-label>
          <input matInput type="text" inputmode="decimal" sgeDecimalInput [(ngModel)]="desconto" />
        </mat-form-field>
      </div>
      <div class="row">
        <mat-form-field appearance="outline" subscriptSizing="dynamic">
          <mat-label>Juros</mat-label>
          <input matInput type="text" inputmode="decimal" sgeDecimalInput [(ngModel)]="juros" />
        </mat-form-field>
        <mat-form-field appearance="outline" subscriptSizing="dynamic">
          <mat-label>Devolução</mat-label>
          <input matInput type="text" inputmode="decimal" sgeDecimalInput [(ngModel)]="devolucao" />
        </mat-form-field>
      </div>
      @if (devolucao() > 0) {
        <mat-form-field appearance="outline" subscriptSizing="dynamic">
          <mat-label>NF de devolução</mat-label>
          <input matInput [(ngModel)]="nfDevolucao" />
        </mat-form-field>
      }

      <p class="recebido">Recebido (pago + desconto + devolução): <strong>{{ recebido() | number:'1.2-2' }}</strong>
        <span class="pend">· saldo da parcela: {{ data.valorPendente | number:'1.2-2' }}</span></p>

      <sge-select-busca rotulo="Transação contábil" subscriptSizing="dynamic" [opcoes]="data.transacoes" [(ngModel)]="idTransContabil" />
      <div class="row">
        <sge-select-busca rotulo="Conta débito" subscriptSizing="dynamic" [opcoes]="data.contas" [(ngModel)]="idContaDeb" />
        <sge-select-busca rotulo="Conta crédito" subscriptSizing="dynamic" [opcoes]="data.contas" [(ngModel)]="idContaCred" />
      </div>

      <mat-form-field appearance="outline" subscriptSizing="dynamic">
        <mat-label>Observação</mat-label>
        <input matInput [(ngModel)]="observacao" />
      </mat-form-field>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-stroked-button (click)="cancelar()">Cancelar</button>
      <button mat-flat-button class="sge-btn-brand" [disabled]="(recebido() <= 0 && juros() <= 0) || (ehCheque() && !numeroCheque().trim())" (click)="confirmar()">
        <mat-icon>price_check</mat-icon> Baixar
      </button>
    </mat-dialog-actions>
  `,
  styles: [`
    .bx { display: flex; flex-direction: column; gap: .6rem; min-width: min(460px, 88vw); padding-top: .5rem; }
    .row { display: flex; gap: .6rem; } .row > * { flex: 1; }
    .recebido { margin: .1rem 0; font-size: .9rem; }
    .recebido .pend { color: var(--sge-text-muted); }
  `],
})
export class BaixaDialogComponent {
  protected readonly data = inject<BaixaDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<BaixaDialogComponent>);

  readonly idFormaPagto = signal(0);
  readonly valor = signal(this.data.valorPendente);
  readonly desconto = signal(0);
  readonly juros = signal(0);
  readonly devolucao = signal(0);
  readonly nfDevolucao = signal('');
  readonly idTransContabil = signal(0);
  readonly idContaDeb = signal(0);
  readonly idContaCred = signal(0);
  readonly observacao = signal('');
  readonly data_ = signal(this.hoje());
  readonly idBanco = signal(0);
  readonly numeroCheque = signal('');
  readonly bomPara_ = signal('');

  /** Forma de pagamento Cheque (tab_formapagto idFormaPagto 2) → revela banco/nº/bom-para. */
  readonly ehCheque = computed(() => this.idFormaPagto() === 2);
  readonly recebido = computed(() => (Number(this.valor()) || 0) + (Number(this.desconto()) || 0) + (Number(this.devolucao()) || 0));

  confirmar(): void {
    const cheque = this.ehCheque();
    this.dialogRef.close({
      idFormaPagto: this.idFormaPagto(), idBanco: cheque ? this.idBanco() : 0,
      dataPagto: Math.floor(new Date(this.data_() + 'T00:00:00').getTime() / 1000),
      valorPago: Number(this.valor()) || 0,
      desconto: Number(this.desconto()) || 0,
      juros: Number(this.juros()) || 0,
      devolucao: Number(this.devolucao()) || 0,
      nfDevolucao: this.nfDevolucao(),
      idTransContabil: this.idTransContabil(),
      idContaDeb: this.idContaDeb(),
      idContaCred: this.idContaCred(),
      observacao: this.observacao(),
      numeroCheque: cheque ? this.numeroCheque().trim() : '',
      dataChequeBomPara: cheque && this.bomPara_() ? Math.floor(new Date(this.bomPara_() + 'T00:00:00').getTime() / 1000) : 0,
    });
  }

  cancelar(): void {
    this.dialogRef.close(undefined);
  }

  private hoje(): string {
    const d = new Date();
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
  }
}
