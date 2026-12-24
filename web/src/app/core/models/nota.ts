export interface NotaListItem {
  id: number;
  numero: number;
  idCorrentista: number;
  correntistaNome: string;
  dataEmissao: number;
  totalNota: number;
  statusDescricao: string;
  cancelada: boolean;
  autorizada: boolean;
}

export interface NotaItem {
  codigo: string;
  descricao: string;
  unidade: string;
  quantidade: number;
  precoUnitario: number;
  desconto: number;
  totalProduto: number;
  icmsValor: number;
  icmsValorSt: number;
  ipiValor: number;
  pisValor: number;
  cofinsValor: number;
}

export interface Nota {
  id: number;
  numero: number;
  idPedido: number;
  idCorrentista: number;
  correntistaNome: string;
  idStatus: number;
  statusDescricao: string;
  dataEmissao: number;
  cfop: string;
  natureza: string;
  modelo: string;
  serie: string;
  clienteNome: string;
  clienteCnpjCpf: string;
  totalProduto: number;
  totalNota: number;
  icmsBase: number;
  icmsValor: number;
  icmsBaseSt: number;
  icmsValorSt: number;
  icmsIsento: number;
  icmsOutros: number;
  ipiValor: number;
  pis: number;
  cofins: number;
  cancelada: boolean;
  chaveAcesso: string;
  protocolo: string;
  autorizada: boolean;
  itens: NotaItem[];
}

export interface NfeResultado {
  autorizada: boolean;
  numero: number;
  chaveAcesso: string;
  protocolo: string;
  cStat: number;
  motivo: string;
  ambiente: number;
}

export interface NfeLoteResultado {
  id: number;
  ok: boolean;
  erros: string[];
}
