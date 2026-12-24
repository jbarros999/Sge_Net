/** Linha da grade (espelha ProdutoListItemDto). */
export interface ProdutoListItem {
  id: number;
  codigo: string;
  descricao: string;
  precoVenda: number;
  quantidadeEstoque: number;
  idSituacaoTributaria: number;
  statusDescricao: string;
}

/** Detalhe completo (espelha ProdutoDto). */
export interface Produto {
  id: number;
  codigo: string;
  descricaoEstoque: string;
  descricaoNotaFiscal: string;
  codigoBarras: string;
  ncm: string;
  codigoFiscal: string;
  idSituacaoTributaria: number;
  idUnidadeVolume: number;
  idUnidadeEmbalagem: number;
  idCategoria: number;
  idFornecedor: number;
  idStatus: number;
  precoCusto: number;
  custoMedio: number;
  precoVenda: number;
  precoMinimo: number;
  precoMaximo: number;
  margem: number;
  quantidadeEstoque: number;
  estoqueMinimo: number;
  estoqueMaximo: number;
  icmsAliquota: number;
  icmsIncidencia: number;
  ipiAliquota: number;
  ipiIncidencia: number;
  margemValorAgregado: number;
  aliquotaIcmsSt: number;
  percentualReducaoSt: number;
}
