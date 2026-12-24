/** Linha da lista de composições (BOM/receita). */
export interface ComposicaoListItem {
  id: number;
  idProduto: number;
  codigoProduto: string;
  produto: string;
  qtdItens: number;
}

/** Item da composição (matéria-prima + peso). Campos de exibição vêm do GET. */
export interface ItemComposicao {
  idProduto: number;
  peso: number;
  codigoProduto: string;
  produto: string;
  materiaPrima: boolean;
}

/** Detalhe da composição (header + itens). */
export interface ComposicaoDetalhe {
  id: number;
  idProduto: number;
  codigoProduto: string;
  produto: string;
  itens: ItemComposicao[];
}
