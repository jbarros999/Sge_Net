import { Component, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { ContaListItem } from '../../core/models/conta';
import { ContasService } from '../../core/contas.service';
import { SgeListaComponent } from '../../shared/sge-lista/sge-lista.component';
import { ListaConfig } from '../../shared/sge-lista/sge-lista.types';

/** Lista de Contas a Receber/Pagar (tipo via rota). */
@Component({
  selector: 'app-contas-lista',
  imports: [SgeListaComponent],
  template: `<sge-lista [config]="config" />`,
})
export class ContasListaComponent {
  private readonly contas = inject(ContasService);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);

  private readonly tipo = (this.rota.snapshot.data['tipo'] as string) ?? 'receber';
  private readonly basePath = this.tipo === 'pagar' ? '/contas-pagar' : '/contas-receber';

  readonly config: ListaConfig<ContaListItem> = {
    titulo: this.tipo === 'pagar' ? 'Contas a Pagar' : 'Contas a Receber',
    icone: this.tipo === 'pagar' ? 'payments' : 'request_quote',
    placeholderBusca: 'Documento ou correntista',
    ordenarPorPadrao: 'vencimento',
    descendentePadrao: true,
    tamanhoPagina: 25,
    comFiltroColuna: true,
    colunas: [
      { campo: 'documento', titulo: 'Documento', chaveOrdenacao: 'documento', filtravel: true, chaveFiltro: 'documento' },
      { campo: 'correntistaNome', titulo: 'Correntista', ordenavel: false, filtravel: true, chaveFiltro: 'correntista' },
      { campo: 'dataVencimento', titulo: 'Vencimento', tipo: 'data', chaveOrdenacao: 'vencimento', filtravel: true, chaveFiltro: 'vencimento' },
      { campo: 'valor', titulo: 'Valor', tipo: 'moeda', chaveOrdenacao: 'valor' },
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status', filtravel: true, chaveFiltro: 'status' },
    ],
    buscar: (filtro) => this.contas.listar(this.tipo, filtro),
    aoSelecionar: (c) => void this.router.navigate([this.basePath, c.id]),
    aoNovo: () => void this.router.navigate([this.basePath, 'novo']),
  };
}
