import { Component, inject } from '@angular/core';
import { EstoquePosicao, RelatoriosService } from '../../core/relatorios.service';
import { SgeListaComponent } from '../../shared/sge-lista/sge-lista.component';
import { ListaConfig } from '../../shared/sge-lista/sge-lista.types';

/** Relatório de Posição de Estoque (saldo atual × custo). Reusa o &lt;sge-lista&gt; (CSV/impressão inclusos). */
@Component({
  selector: 'app-estoque-posicao',
  imports: [SgeListaComponent],
  template: `<sge-lista [config]="config" />`,
})
export class EstoquePosicaoComponent {
  private readonly relatorios = inject(RelatoriosService);

  readonly config: ListaConfig<EstoquePosicao> = {
    titulo: 'Estoque — Posição',
    icone: 'inventory_2',
    placeholderBusca: 'Código ou produto',
    ordenarPorPadrao: 'produto',
    tamanhoPagina: 50,
    colunas: [
      { campo: 'codigo', titulo: 'Código', ordenavel: false },
      { campo: 'produto', titulo: 'Produto', ordenavel: false },
      { campo: 'quantEstoque', titulo: 'Saldo', tipo: 'numero', ordenavel: false },
      { campo: 'precoCusto', titulo: 'Custo unit.', tipo: 'moeda', ordenavel: false },
      { campo: 'valorTotal', titulo: 'Valor em estoque', tipo: 'moeda', ordenavel: false },
    ],
    buscar: (filtro) => this.relatorios.estoquePosicao(filtro),
  };
}
