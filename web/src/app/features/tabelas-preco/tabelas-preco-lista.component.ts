import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { TabelaPrecoListItem } from '../../core/models/tabela-preco';
import { TabelasPrecoService } from '../../core/tabelas-preco.service';
import { SgeListaComponent } from '../../shared/sge-lista/sge-lista.component';
import { ListaConfig } from '../../shared/sge-lista/sge-lista.types';

/** idRotina de Tabela de Preço (_cad_rotinas). */
const ROTINA_PRECOS = 79;

@Component({
  selector: 'app-tabelas-preco-lista',
  imports: [SgeListaComponent],
  template: `<sge-lista [config]="config" />`,
})
export class TabelasPrecoListaComponent {
  private readonly tabelas = inject(TabelasPrecoService);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);

  readonly config: ListaConfig<TabelaPrecoListItem> = {
    titulo: 'Tabelas de Preço',
    icone: 'sell',
    placeholderBusca: 'Código ou descrição',
    ordenarPorPadrao: 'descricao',
    tamanhoPagina: 25,
    colunas: [
      { campo: 'codigo', titulo: 'Código' },
      { campo: 'descricao', titulo: 'Tabela' },
      { campo: 'margemVenda', titulo: 'Margem %', tipo: 'numero', ordenavel: false },
      { campo: 'qtdItens', titulo: 'Produtos', tipo: 'inteiro', ordenavel: false },
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status' },
    ],
    buscar: (filtro) => this.tabelas.listar(filtro),
    aoSelecionar: (t) => void this.router.navigate(['/tabelas-preco', t.id]),
    aoNovo: this.auth.podeIncluir(ROTINA_PRECOS)
      ? () => void this.router.navigate(['/tabelas-preco', 'novo'])
      : undefined,
    aoInativar: this.auth.podeExcluir(ROTINA_PRECOS)
      ? (t) => this.tabelas.inativar(t.id)
      : undefined,
  };
}
