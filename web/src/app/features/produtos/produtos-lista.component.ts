import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { ProdutoListItem } from '../../core/models/produto';
import { ProdutosService } from '../../core/produtos.service';
import { SgeListaComponent } from '../../shared/sge-lista/sge-lista.component';
import { ListaConfig } from '../../shared/sge-lista/sge-lista.types';

/** idRotina de Produtos (_cad_rotinas) — base do controle de acesso. */
const ROTINA_PRODUTOS = 12;

/** Tela de consulta de Produtos: fornece a config ao &lt;sge-lista&gt; genérico. */
@Component({
  selector: 'app-produtos-lista',
  imports: [SgeListaComponent],
  template: `<sge-lista [config]="config" />`,
})
export class ProdutosListaComponent {
  private readonly produtos = inject(ProdutosService);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);

  readonly config: ListaConfig<ProdutoListItem> = {
    titulo: 'Produtos',
    icone: 'inventory_2',
    placeholderBusca: 'Código ou descrição',
    ordenarPorPadrao: 'descricao',
    tamanhoPagina: 25,
    colunas: [
      { campo: 'codigo', titulo: 'Código' },
      { campo: 'descricao', titulo: 'Descrição' },
      { campo: 'precoVenda', titulo: 'Preço venda', tipo: 'moeda' },
      { campo: 'quantidadeEstoque', titulo: 'Estoque', tipo: 'numero', chaveOrdenacao: 'estoque' },
      {campo: 'ehMateriaPrima', titulo: 'Matéria-prima'  },
      {campo: 'ehProdutoAcabado', titulo: 'Produto acabado'},  
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status' }
    ],
    buscar: (filtro) => this.produtos.listar(filtro),
    aoSelecionar: (p) => void this.router.navigate(['/produtos', p.id]),
    aoNovo: this.auth.podeIncluir(ROTINA_PRODUTOS)
      ? () => void this.router.navigate(['/produtos', 'novo'])
      : undefined,
    aoInativar: this.auth.podeExcluir(ROTINA_PRODUTOS)
      ? (p) => this.produtos.inativar(p.id)
      : undefined,
  };
}
