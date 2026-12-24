import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { MatSnackBar } from '@angular/material/snack-bar';
import { tap } from 'rxjs';
import { AuthService } from '../../core/auth.service';
import { NotaListItem, NfeLoteResultado } from '../../core/models/nota';
import { NotasService } from '../../core/notas.service';
import { SgeListaComponent } from '../../shared/sge-lista/sge-lista.component';
import { ListaConfig } from '../../shared/sge-lista/sge-lista.types';

/** Lista de Notas Fiscais. */
@Component({
  selector: 'app-notas-lista',
  imports: [SgeListaComponent],
  template: `<sge-lista [config]="config" />`,
})
export class NotasListaComponent {
  private readonly notas = inject(NotasService);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);
  private readonly snack = inject(MatSnackBar);

  private readonly rotina = 22;

  readonly config: ListaConfig<NotaListItem> = {
    titulo: 'Notas Fiscais',
    icone: 'description',
    placeholderBusca: 'Número ou correntista',
    ordenarPorPadrao: 'emissao',
    descendentePadrao: true,
    tamanhoPagina: 25,
    comFiltroColuna: true,
    colunas: [
      { campo: 'numero', titulo: 'Número', chaveOrdenacao: 'numero', filtravel: true, chaveFiltro: 'numero' },
      { campo: 'correntistaNome', titulo: 'Correntista', ordenavel: false, filtravel: true, chaveFiltro: 'correntista' },
      { campo: 'dataEmissao', titulo: 'Emissão', tipo: 'data', chaveOrdenacao: 'emissao', filtravel: true, chaveFiltro: 'emissao' },
      { campo: 'totalNota', titulo: 'Total', tipo: 'moeda', chaveOrdenacao: 'valor' },
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status', filtravel: true, chaveFiltro: 'status' },
    ],
    buscar: (filtro) => this.notas.listar(filtro),
    aoSelecionar: (n) => void this.router.navigate(['/notas', n.id]),
    selecao: this.auth.podeAlterar(this.rotina)
      ? {
          idDe: (n: NotaListItem) => n.id,
          habilitada: (n: NotaListItem) => !n.cancelada && !n.autorizada,
          acaoRotulo: 'Transmitir selecionadas',
          acaoIcone: 'send',
          executar: (ids: number[]) => this.notas.transmitirLote(ids).pipe(tap((res) => this.resumo(res))),
        }
      : undefined,
  };

  private resumo(res: NfeLoteResultado[]): void {
    const ok = res.filter((r) => r.ok).length;
    const falhas = res.filter((r) => !r.ok);
    let msg = `${ok} NF-e(s) transmitida(s).`;
    if (falhas.length) {
      msg += ` ${falhas.length} com erro: ` +
        falhas.map((r) => `#${r.id}: ${r.erros[0] ?? 'falha'}`).join(' | ');
    }
    this.snack.open(msg, 'OK', { duration: falhas.length ? 9000 : 3500 });
  }
}
