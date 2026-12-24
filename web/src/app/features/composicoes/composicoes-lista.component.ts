import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { ComposicaoListItem } from '../../core/models/composicao';
import { ComposicoesService } from '../../core/composicoes.service';
import { SgeListaComponent } from '../../shared/sge-lista/sge-lista.component';
import { ListaConfig } from '../../shared/sge-lista/sge-lista.types';

/** idRotina de Composição (_cad_rotinas). */
const ROTINA_COMPOSICAO = 123;

/** Tela de consulta de Composições (BOM/receita): fornece a config ao &lt;sge-lista&gt; genérico. */
@Component({
  selector: 'app-composicoes-lista',
  imports: [SgeListaComponent],
  template: `<sge-lista [config]="config" />`,
})
export class ComposicoesListaComponent {
  private readonly composicoes = inject(ComposicoesService);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);

  readonly config: ListaConfig<ComposicaoListItem> = {
    titulo: 'Composições',
    icone: 'science',
    placeholderBusca: 'Produto acabado ou código',
    ordenarPorPadrao: 'produto',
    tamanhoPagina: 25,
    colunas: [
      { campo: 'codigoProduto', titulo: 'Código' },
      { campo: 'produto', titulo: 'Produto acabado' },
      { campo: 'qtdItens', titulo: 'Itens (MP)', ordenavel: false },
    ],
    buscar: (filtro) => this.composicoes.listar(filtro),
    aoSelecionar: (c) => void this.router.navigate(['/composicoes', c.id]),
    aoNovo: this.auth.podeIncluir(ROTINA_COMPOSICAO)
      ? () => void this.router.navigate(['/composicoes', 'novo'])
      : undefined,
  };
}
