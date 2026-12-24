import { Component, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { MatSnackBar } from '@angular/material/snack-bar';
import { tap } from 'rxjs';
import { AuthService } from '../../core/auth.service';
import { PedidoListItem } from '../../core/models/pedido';
import { PedidosService, ResultadoLote } from '../../core/pedidos.service';
import { SgeListaComponent } from '../../shared/sge-lista/sge-lista.component';
import { ListaConfig } from '../../shared/sge-lista/sge-lista.types';
import { PedidoConfirmacaoToastComponent } from './pedido-confirmacao-toast.component';

/** Lista de Pedidos (Saída ou Entrada — tipo/rotina vêm da rota). */
@Component({
  selector: 'app-pedidos-lista',
  imports: [SgeListaComponent],
  template: `<sge-lista [config]="config" />`,
})
export class PedidosListaComponent {
  private readonly pedidos = inject(PedidosService);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);
  private readonly auth = inject(AuthService);
  private readonly snack = inject(MatSnackBar);

  private readonly tipo = (this.rota.snapshot.data['tipo'] as string) ?? 'saida';
  private readonly rotina = this.tipo === 'entrada' ? 53 : 17;
  private readonly basePath = this.tipo === 'entrada' ? '/pedidos-entrada' : '/pedidos-saida';

  readonly config: ListaConfig<PedidoListItem> = {
    titulo: this.tipo === 'entrada' ? 'Pedidos de Entrada' : 'Pedidos de Saída',
    icone: 'receipt_long',
    placeholderBusca: 'Nº ou correntista',
    ordenarPorPadrao: 'data',
    descendentePadrao: true,
    tamanhoPagina: 25,
    comFiltroColuna: true,
    colunas: [
      { campo: 'id', titulo: 'Nº', chaveOrdenacao: 'numero', filtravel: true, chaveFiltro: 'numero' },
      { campo: 'dataPedido', titulo: 'Data', tipo: 'data', chaveOrdenacao: 'data', filtravel: true, chaveFiltro: 'data' },
      { campo: 'correntistaNome', titulo: 'Correntista', ordenavel: false, filtravel: true, chaveFiltro: 'correntista' },
      { campo: 'totalPedido', titulo: 'Total', tipo: 'moeda', chaveOrdenacao: 'total' },
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status', filtravel: true, chaveFiltro: 'status' },
    ],
    buscar: (filtro) => this.pedidos.listar(this.tipo, filtro),
    aoSelecionar: (p) => void this.router.navigate([this.basePath, p.id]),
    aoNovo: this.auth.podeIncluir(this.rotina)
      ? () => void this.router.navigate([this.basePath, 'novo'])
      : undefined,
    aoInativar: this.auth.podeExcluir(this.rotina)
      ? (p) => this.pedidos.cancelar(p.id)
      : undefined,
    // Confirmação em lote: marca os pedidos Abertos na lista e confirma todos (gera nota/estoque/financeiro).
    selecao: this.auth.podeAlterar(this.rotina)
      ? {
          idDe: (p: PedidoListItem) => p.id,
          habilitada: (p: PedidoListItem) => (p.statusDescricao ?? '').trim().toLowerCase() === 'aberto',
          acaoRotulo: 'Confirmar selecionados',
          acaoIcone: 'playlist_add_check',
          executar: (ids: number[]) => this.pedidos.confirmarLote(ids).pipe(tap((res) => this.resumo(res))),
        }
      : undefined,
  };

  /** Resumo do lote: quantos confirmaram e os erros dos que falharam. */
  private resumo(res: ResultadoLote[]): void {
    const ok = res.filter((r) => r.ok).length;
    const falhas = res.filter((r) => !r.ok);
    const falhasToast = falhas.map((f) => ({
      pedidoId: f.id,
      mensagens: f.erros[0]?.startsWith('Estoque insuficiente') ? f.erros.slice(1) : f.erros,
    }));

    if (falhas.length) {
      this.snack.openFromComponent(PedidoConfirmacaoToastComponent, {
        data: {
          titulo: 'Pedidos não confirmados',
          resumo: `${ok} confirmado(s); ${falhas.length} com pendências. Confira os detalhes:`,
          falhas: falhasToast,
        },
        duration: 15000,
        horizontalPosition: 'center',
        panelClass: 'pedido-confirmacao-toast-panel',
        verticalPosition: 'top',
      });
      return;
    }

    let msg = `${ok} pedido(s) confirmado(s).`;
    this.snack.open(msg, 'OK', { duration: 3500 });
  }
}
