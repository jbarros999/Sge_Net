import { Component, inject, input, model } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { FichaDialogComponent, FichaDialogData } from '../ficha-dialog/ficha-dialog.component';
import { CampoFicha } from '../sge-ficha/sge-ficha.types';
import { ColunaLista } from '../sge-lista/sge-lista.types';

type Linha = Record<string, unknown>;

/**
 * Grade-filho 1:N genérica (endereços, contatos, …). Mostra as linhas numa tabela e edita cada uma
 * num diálogo que reusa o &lt;sge-ficha&gt;. Tudo client-side: a lista (`linhas`, two-way) é persistida
 * junto no save do mestre (paridade com o DELETE+reinsert do funSave do legado).
 */
@Component({
  selector: 'sge-grade-filho',
  imports: [MatButtonModule, MatIconModule, MatTooltipModule],
  template: `
    <div class="gf__cab">
      <h3>{{ titulo() }}</h3>
      <button mat-stroked-button class="sge-btn-brand-contrast" (click)="adicionar()">
        <mat-icon>add</mat-icon> Adicionar
      </button>
    </div>

    @if (linhas().length) {
      <table class="gf__tab">
        <thead>
          <tr>
            @for (c of colunas(); track c.campo) { <th>{{ c.titulo }}</th> }
            <th class="gf__acoes-col"></th>
          </tr>
        </thead>
        <tbody>
          @for (linha of linhas(); track $index) {
            <tr (dblclick)="editar($index)">
              @for (c of colunas(); track c.campo) { <td>{{ linha[c.campo] }}</td> }
              <td class="gf__acoes-col">
                <button mat-icon-button matTooltip="Editar" (click)="editar($index)">
                  <mat-icon>edit</mat-icon>
                </button>
                <button mat-icon-button matTooltip="Remover" (click)="remover($index)">
                  <mat-icon>delete</mat-icon>
                </button>
              </td>
            </tr>
          }
        </tbody>
      </table>
    } @else {
      <p class="gf__vazio">Nenhum registro. Use “Adicionar”.</p>
    }
  `,
  styles: [`
    .gf__cab { display: flex; align-items: center; justify-content: space-between; margin: .5rem 0; }
    .gf__cab h3 { margin: 0; color: var(--sge-brand, #283593); }
    .gf__tab { width: 100%; border-collapse: collapse; }
    .gf__tab th, .gf__tab td { text-align: left; padding: .35rem .6rem; border-bottom: 1px solid #eee; }
    .gf__tab th { font-size: .8rem; color: rgba(0,0,0,.6); font-weight: 600; }
    .gf__tab tbody tr { cursor: pointer; }
    .gf__tab tbody tr:hover { background: #f5f6fb; }
    .gf__acoes-col { width: 96px; text-align: right; white-space: nowrap; }
    .gf__vazio { color: rgba(0,0,0,.55); font-style: italic; }
  `],
})
export class SgeGradeFilhoComponent {
  readonly titulo = input.required<string>();
  /** Colunas exibidas na tabela (normalmente os campos texto principais). */
  readonly colunas = input.required<ColunaLista<Linha>[]>();
  /** Campos do formulário de add/editar (diálogo). */
  readonly campos = input.required<CampoFicha[]>();
  /** Valores-padrão de uma linha nova. */
  readonly modeloNovo = input<Linha>({});
  /** Lista de linhas (two-way). */
  readonly linhas = model<Linha[]>([]);

  private readonly dialog = inject(MatDialog);

  adicionar(): void {
    this.abrir({ ...this.modeloNovo() }).subscribe((valor) => {
      if (valor) this.linhas.update((arr) => [...arr, valor]);
    });
  }

  editar(indice: number): void {
    this.abrir({ ...this.linhas()[indice] }).subscribe((valor) => {
      if (valor) this.linhas.update((arr) => arr.map((l, i) => (i === indice ? valor : l)));
    });
  }

  remover(indice: number): void {
    this.linhas.update((arr) => arr.filter((_, i) => i !== indice));
  }

  private abrir(modelo: Linha) {
    return this.dialog
      .open(FichaDialogComponent, {
        data: { titulo: this.titulo(), campos: this.campos(), modelo } satisfies FichaDialogData,
      })
      .afterClosed();
  }
}
