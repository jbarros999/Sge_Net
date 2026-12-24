/** Linha da lista de tabelas de preço. */
export interface TabelaPrecoListItem {
  id: number;
  codigo: string;
  descricao: string;
  margemVenda: number;
  qtdItens: number;
  statusDescricao: string;
  ativo: boolean;
}

/** Item de preço (produto + preços). */
export interface ItemPreco {
  idProduto: number;
  precoVenda: number;
  precoMinimo: number;
  precoMaximo: number;
  custoMedio: number;
  codigoProduto: string;
  produto: string;
}

/** Detalhe da tabela de preço (cabeçalho + itens). */
export interface TabelaPrecoDetalhe {
  id: number;
  codigo: string;
  descricao: string;
  idCategoria: number;
  margemVenda: number;
  margemMinima: number;
  margemMaxima: number;
  idStatus: number;
  itens: ItemPreco[];
}
