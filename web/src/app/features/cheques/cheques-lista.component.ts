import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { ChequeListItem, ChequesService } from '../../core/cheques.service';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { EMPTY, switchMap, tap } from 'rxjs';
import { SgeListaComponent } from '../../shared/sge-lista/sge-lista.component';
import { ListaConfig } from '../../shared/sge-lista/sge-lista.types';
import {
  ChequesLiquidarLoteDialogComponent,
  ChequeLiquidarLoteDialogData,
  ChequeLiquidarLoteValor,
} from './cheques-liquidar-lote-dialog.component';

const ROTINA_CHEQUE = 75;

@Component({
  selector: 'app-cheques-lista',
  imports: [SgeListaComponent],
  template: `
    <p class="ajuda">A seleção em lote aceita cheques com baixa de origem contabilizada; cheques cadastrados manualmente ficam indisponíveis.</p>
    <sge-lista [config]="config" />
  `,
  styles: [`.ajuda { margin: .75rem 1rem 0; color: var(--sge-text-secondary); font-size: .85rem; }`],
})
export class ChequesListaComponent {
  private readonly cheques = inject(ChequesService);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);
  private readonly dialog = inject(MatDialog);
  private readonly snack = inject(MatSnackBar);

  readonly config: ListaConfig<ChequeListItem> = {
    titulo: 'Controle de Cheques',
    icone: 'request_quote',
    placeholderBusca: 'Nº do cheque ou emitente',
    ordenarPorPadrao: 'vencimento',
    descendentePadrao: true,
    tamanhoPagina: 25,
    colunas: [
      { campo: 'numeroCheque', titulo: 'Cheque', chaveOrdenacao: 'numero' },
      { campo: 'pedidoOrigem', titulo: 'Pedido de origem', ordenavel: false },
      { campo: 'banco', titulo: 'Banco', ordenavel: false },
      { campo: 'emitente', titulo: 'Emitente', chaveOrdenacao: 'emitente' },
      { campo: 'valor', titulo: 'Valor', tipo: 'moeda', chaveOrdenacao: 'valor' },
      { campo: 'dataVencimento', titulo: 'Vencimento', tipo: 'data', chaveOrdenacao: 'vencimento' },
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status' },
    ],
    buscar: (filtro) => this.cheques.listar(filtro),
    aoSelecionar: (c) => void this.router.navigate(['/cheques', c.id]),
    aoNovo: this.auth.podeIncluir(ROTINA_CHEQUE)
      ? () => void this.router.navigate(['/cheques', 'novo'])
      : undefined,
    selecao: this.auth.podeAlterar(ROTINA_CHEQUE)
      ? {
          idDe: (c: ChequeListItem) => c.id,
          habilitada: (c: ChequeListItem) =>
            [11, 12, 14, 17].includes(c.idStatus) && c.temBaixaContabil,
          acaoRotulo: 'Liquidar selecionados',
          acaoIcone: 'price_check',
          executar: (ids: number[]) => {
            const ref = this.dialog.open<
              ChequesLiquidarLoteDialogComponent,
              ChequeLiquidarLoteDialogData,
              ChequeLiquidarLoteValor
            >(ChequesLiquidarLoteDialogComponent, { data: { quantidade: ids.length } });
            return ref.afterClosed().pipe(
              switchMap((liquidacao) => liquidacao
                ? this.cheques.liquidarLote(ids, liquidacao.dataCompensacao)
                : EMPTY),
              tap(() => this.snack.open(`${ids.length} cheque(s) liquidado(s).`, 'OK', { duration: 3500 })),
            );
          },
        }
      : undefined,
  };
}
