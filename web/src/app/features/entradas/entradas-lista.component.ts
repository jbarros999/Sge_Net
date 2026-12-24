import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { EntradaListItem, EntradasService } from '../../core/entradas.service';
import { SgeListaComponent } from '../../shared/sge-lista/sge-lista.component';
import { ListaConfig } from '../../shared/sge-lista/sge-lista.types';

const ROTINA_ENTRADA = 132;

@Component({
  selector: 'app-entradas-lista',
  imports: [SgeListaComponent],
  template: `<sge-lista [config]="config" />`,
})
export class EntradasListaComponent {
  private readonly entradas = inject(EntradasService);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);

  readonly config: ListaConfig<EntradaListItem> = {
    titulo: 'NF de Fornecedor',
    icone: 'local_shipping',
    placeholderBusca: 'Fornecedor ou nº do documento',
    ordenarPorPadrao: 'data',
    descendentePadrao: true,
    tamanhoPagina: 25,
    colunas: [
      { campo: 'id', titulo: 'Nº', tipo: 'inteiro' },
      { campo: 'fornecedor', titulo: 'Fornecedor', chaveOrdenacao: 'fornecedor' },
      { campo: 'docto', titulo: 'Documento', tipo: 'inteiro', ordenavel: false },
      { campo: 'data', titulo: 'Data', tipo: 'data' },
      { campo: 'totalPedido', titulo: 'Total', tipo: 'moeda', chaveOrdenacao: 'total' },
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status' },
    ],
    buscar: (filtro) => this.entradas.listar(filtro),
    aoSelecionar: (e) => void this.router.navigate(['/entradas', e.id]),
    aoNovo: this.auth.podeIncluir(ROTINA_ENTRADA)
      ? () => void this.router.navigate(['/entradas', 'novo'])
      : undefined,
  };
}
