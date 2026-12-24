import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { ProducaoListItem } from '../../core/models/producao';
import { ProducoesService } from '../../core/producoes.service';
import { SgeListaComponent } from '../../shared/sge-lista/sge-lista.component';
import { ListaConfig } from '../../shared/sge-lista/sge-lista.types';

/** idRotina de Produção (_cad_rotinas). */
const ROTINA_PRODUCAO = 124;

/** Tela de consulta de Ordens de Produção: fornece a config ao &lt;sge-lista&gt; genérico. */
@Component({
  selector: 'app-producoes-lista',
  imports: [SgeListaComponent],
  template: `<sge-lista [config]="config" />`,
})
export class ProducoesListaComponent {
  private readonly producoes = inject(ProducoesService);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);

  readonly config: ListaConfig<ProducaoListItem> = {
    titulo: 'Ordens de Produção',
    icone: 'precision_manufacturing',
    placeholderBusca: 'Produto, código ou nº da OP',
    ordenarPorPadrao: 'data',
    descendentePadrao: true,
    tamanhoPagina: 25,
    colunas: [
      { campo: 'id', titulo: 'OP', tipo: 'inteiro', chaveOrdenacao: 'id' },
      { campo: 'produto', titulo: 'Produto acabado', chaveOrdenacao: 'produto' },
      { campo: 'quantPedida', titulo: 'A produzir', tipo: 'numero', ordenavel: false },
      { campo: 'quantBaixa', titulo: 'Produzido', tipo: 'numero', ordenavel: false },
      { campo: 'data', titulo: 'Data', tipo: 'data', chaveOrdenacao: 'data' },
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status' },
    ],
    buscar: (filtro) => this.producoes.listar(filtro),
    aoSelecionar: (o) => void this.router.navigate(['/producoes', o.id]),
    aoNovo: this.auth.podeIncluir(ROTINA_PRODUCAO)
      ? () => void this.router.navigate(['/producoes', 'novo'])
      : undefined,
  };
}
