/** Linha do resumo (agrupado por número de lote) — mestre da tela master-detail. */
export interface LoteResumoItem {
  loteNumero: number;
  qtdEntregas: number;
  valorTotal: number;
  dataInicio: number;
  dataFim: number;
  qtdAbertos: number;
}

/** Linha da lista de lotes de recebimento (entrega = um registro arq_loterecto). */
export interface LoteListItem {
  id: number;
  loteNumero: number;
  produtor: string;
  dataRecto: number;
  dataColheita: number;
  valorTotal: number;
  statusDescricao: string;
  aberto: boolean;
}

/** Item do lote (matéria-prima recebida + quantidade/peso/valores/perdas). */
export interface ItemLote {
  idProduto: number;
  idUnidade: number;
  qtdeRecebida: number;
  pesoRecebido: number;
  valorUnitario: number;
  valorTotal: number;
  qtdePerda: number;
  pesoPerda: number;
  codigoProduto: string;
  produto: string;
  materiaPrima: boolean;
}

/** Detalhe do lote (header + itens). */
export interface LoteDetalhe {
  id: number;
  idCorrentista: number;
  produtor: string;
  idStatus: number;
  loteNumero: number;
  dataRecto: string;
  dataColheita: string;
  dataBaixa: string;
  valorTotal: number;
  valorPerdas: number;
  observacao: string;
  itens: ItemLote[];
}
