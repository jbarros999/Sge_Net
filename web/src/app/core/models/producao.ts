/** Linha da lista de ordens de produção. */
export interface ProducaoListItem {
  id: number;
  codigoProduto: string;
  produto: string;
  quantPedida: number;
  quantBaixa: number;
  data: number;
  statusDescricao: string;
  produzido: boolean;
}

/** Lote candidato ao consumo (composição × MP × lotes abertos). */
export interface LoteCandidato {
  idLoteRecto: number;
  loteNumero: number;
  dataColheita: number;
  idProduto: number;
  codigoProduto: string;
  produto: string;
  produtor: string;
  idUnidade: number;
  pesoLote: number;
  saldoUnidades: number;
  disponivelKg: number;
  pesoItem: number;
}

/** Item consumido (no detalhe de uma OP). */
export interface ItemProducao {
  idLoteRecto: number;
  idProduto: number;
  idUnidade: number;
  quantDisponivel: number;
  quantProduzida: number;
  loteNumero: number;
  produto: string;
  produtor: string;
}

/** Detalhe de uma ordem de produção. */
export interface ProducaoDetalhe {
  id: number;
  idProduto: number;
  codigoProduto: string;
  produto: string;
  idStatus: number;
  quantPedida: number;
  quantBaixa: number;
  dataCadastro: string;
  dataBaixa: string;
  observacao: string;
  itens: ItemProducao[];
}
