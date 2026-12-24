/** Linha da lista de correntistas. */
export interface CorrentistaListItem {
  id: number;
  codigo: string;
  razaoSocial: string;
  nomeFantasia: string;
  local: string;
  cnpjCpf: string;
  statusDescricao: string;
  ativo: boolean;
}

export interface Endereco {
  id: number;
  idCategoria: number;
  idUf: number;
  idMunicipio: number;
  idPais: number;
  cep: string;
  logradouro: string;
  numero: string;
  complemento: string;
  bairro: string;
  observacao: string;
}

export interface Contato {
  id: number;
  idMeiosContato: number;
  nome: string;
  cargo: string;
  meioContato: string;
  cnpjCpf: string;
  observacao: string;
}

/** Papel Cliente (editáveis + históricos read-only). */
export interface PapelCliente {
  idVendedor: number;
  idTransportador: number;
  idFormaPagto: number;
  idFormulaPagto: number;
  idTabPreco: number;
  prazoPagto: string;
  referencias: string;
  limiteCredito: number;
  desconto: number;
  codSuframa: string;
  roteiroEntrega: string;
  dataUltVenda: number;
  valorUltVenda: number;
  fatAnual: number;
  balTresUltAno: number;
}

/** Papel Fornecedor (editáveis + históricos read-only). */
export interface PapelFornecedor {
  idComprador: number;
  idTransportador: number;
  idFormaPagto: number;
  idFormulaPagto: number;
  idTabPreco: number;
  prazoPagto: string;
  referencias: string;
  limiteCredito: number;
  desconto: number;
  dataUltCompra: number;
  valorUltCompra: number;
  fatAnual: number;
  balTresUltAno: number;
}

export interface PapelVendedor {
  codigo: string;
  idCategoria: number;
  idComissao: number;
  comissao: number;
  limiteCredito: number;
  observacao: string;
  dataUltVenda: number;
  valorUltVenda: number;
}

export interface PapelComprador {
  codigo: string;
  idCategoria: number;
  idFuncionario: number;
  regiao: string;
  idComissao: number;
  comissao: number;
  limiteCredito: number;
  observacao: string;
  dataUltVenda: number;
  valorUltVenda: number;
}

export interface PapelTransportador {
  idCategoria: number;
  observacao: string;
}

export interface PapelMeeiro {
  idCategoria: number;
  observacao: string;
}

export interface PapelFuncionario {
  idCategoria: number;
  idUf: number;
  codigo: string;
  nomeFantasia: string;
  razaoSocial: string;
  cpf: string;
  rg: string;
  cep: string;
  logradouro: string;
  numero: string;
  complemento: string;
  bairro: string;
  municipio: string;
  observacao: string;
  referencias: string;
}

/** CNAE vinculado ao correntista (cad_cnae → tab_cnae). */
export interface Cnae {
  id: number;
  codigo: string;
  descricao: string;
}

/** Detalhe do correntista (mestre + filhos 1:N + papéis). */
export interface CorrentistaDetalhe {
  id: number;
  codigo: string;
  razaoSocial: string;
  nomeFantasia: string;
  local: string;
  cnpjCpf: string;
  ieRg: string;
  idStatus: number;
  idCategoria: number;
  idNatJuridica: number;
  observacao: string;
  codigoBarra: string;
  eanEntrega: string;
  eanCobranca: string;
  enderecos: Endereco[];
  contatos: Contato[];
  cnaes: Cnae[];
  cliente: PapelCliente | null;
  fornecedor: PapelFornecedor | null;
  vendedor: PapelVendedor | null;
  comprador: PapelComprador | null;
  transportador: PapelTransportador | null;
  funcionario: PapelFuncionario | null;
  meeiro: PapelMeeiro | null;
}
