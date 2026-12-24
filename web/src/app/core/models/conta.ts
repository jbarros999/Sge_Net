export interface ContaListItem {
  id: number;
  documento: string;
  idPedido: number;
  idCorrentista: number;
  correntistaNome: string;
  valor: number;
  dataVencimento: number;
  statusDescricao: string;
  pago: boolean;
}

export interface Baixa {
  id: number;
  idFormaPagto: number;
  idBanco: number;
  dataPagto: number;
  valorPago: number;
  desconto: number;
  juros: number;
  devolucao: number;
  numeroCheque: string;
}

export interface ParcelaConta {
  id: number;
  parcela: number;
  dataVencto: number;
  valorPagar: number;
  valorPendente: number;
  valorPago: number;
  pago: boolean;
  idStatus: number;
  baixas: Baixa[];
}

export interface Conta {
  id: number;
  tipo: string;
  idPedido: number;
  idCorrentista: number;
  correntistaNome: string;
  documento: string;
  valor: number;
  dataVencimento: number;
  dataCadastro: number;
  idStatus: number;
  statusDescricao: string;
  pago: boolean;
  prazoPagto: string;
  parcelas: ParcelaConta[];
}
