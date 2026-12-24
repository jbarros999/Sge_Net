export interface PedidoListItem {
  id: number;
  dataPedido: number;
  idCorrentista: number;
  correntistaNome: string;
  totalPedido: number;
  statusDescricao: string;
  cancelado: boolean;
}

/** Item do pedido com fiscal já calculado (vem do servidor). */
export interface ItemPedidoDto {
  idProduto: number;
  codigo: string;
  descricao: string;
  unidade: string;
  idUnidade: number;
  idSitTrib: number;
  quantidade: number;
  precoUnitario: number;
  desconto: number;
  totalProduto: number;
  icmsBase: number;
  icmsValor: number;
  icmsBaseSt: number;
  icmsValorSt: number;
  ipiValor: number;
  pisValor: number;
  cofinsValor: number;
  cfop: string;
}

export interface VencimentoDto {
  parcela: number;
  dataVencto: number;
  valor: number;
}

export interface Pedido {
  id: number;
  tipo: string;
  idStatus: number;
  statusDescricao: string;
  idCorrentista: number;
  correntistaNome: string;
  idVendedor: number;
  idTransportador: number;
  idNatureza1: number;
  idNatureza2: number;
  idFormaPagto: number;
  idFormulaPagto: number;
  prazoPagto: string;
  frete: number;
  seguro: number;
  despesas: number;
  desconto: number;
  observacao: string;
  dataPedido: number;
  totalProduto: number;
  totalPedido: number;
  icmsBase: number;
  icmsValor: number;
  icmsIsento: number;
  icmsOutros: number;
  icmsBaseSt: number;
  icmsValorSt: number;
  ipiBase: number;
  ipiValor: number;
  inssValor: number;
  pisBase: number;
  pisValor: number;
  cofinsBase: number;
  cofinsValor: number;
  itens: ItemPedidoDto[];
  vencimentos: VencimentoDto[];
}

/** Item de entrada (só o essencial; o fiscal é prefillado do produto no servidor). */
export interface ItemPedidoInput {
  idProduto: number;
  quantidade: number;
  precoUnitario: number;
  desconto: number;
}
