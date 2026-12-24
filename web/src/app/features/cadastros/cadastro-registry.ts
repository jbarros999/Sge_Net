import { ColunaLista } from '../../shared/sge-lista/sge-lista.types';
import { CampoFicha } from '../../shared/sge-ficha/sge-ficha.types';

/**
 * Definição declarativa de um cadastro auxiliar (config por tabela). Cada entrada vira
 * lista + ficha reaproveitando os genéricos <sge-lista>/<sge-ficha>. O backend é por tabela
 * (endpoint próprio); aqui fica só a config de apresentação/edição.
 */
export interface CadastroDef {
  slug: string;
  endpoint: string;
  titulo: string;
  icone: string;
  ordenarPorPadrao: string;
  placeholderBusca?: string;
  colunas: ColunaLista<Record<string, unknown>>[];
  campos: CampoFicha[];
  /** Suporta inativação (soft-delete) pela lista? Só tabelas com flag de ativo confiável. */
  permiteInativar?: boolean;
  /** idRotina (_cad_rotinas) p/ controle de acesso. Ausente = sem rotina (não gateável → liberado). */
  idRotina?: number;
}

/** Registro dos cadastros auxiliares. Novos itens entram aqui + no menu (Tabelas). */
export const CADASTROS: Record<string, CadastroDef> = {
  'modalidades-bcst': {
    slug: 'modalidades-bcst',
    endpoint: 'modalidades-bcst',
    titulo: 'Modalidade BC ST',
    icone: 'receipt_long',
    ordenarPorPadrao: 'descricao',
    placeholderBusca: 'Descrição',
    colunas: [{ campo: 'descricao', titulo: 'Descrição' }],
    campos: [{ campo: 'descricao', rotulo: 'Descrição', largura: 4 }],
  },
  'unidades': {
    slug: 'unidades',
    endpoint: 'unidades',
    titulo: 'Unidades',
    icone: 'straighten',
    idRotina: 16,
    ordenarPorPadrao: 'descricao',
    placeholderBusca: 'Código, sigla ou descrição',
    colunas: [
      { campo: 'codigo', titulo: 'Código' },
      { campo: 'sigla', titulo: 'Sigla' },
      { campo: 'descricao', titulo: 'Descrição' },
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status' },
    ],
    campos: [
      { campo: 'codigo', rotulo: 'Código' },
      { campo: 'sigla', rotulo: 'Sigla' },
      { campo: 'descricao', rotulo: 'Descrição', largura: 2 },
    ],
  },
  'csosn': {
    slug: 'csosn',
    endpoint: 'csosn',
    titulo: 'CSOSN (Simples)',
    icone: 'receipt_long',
    ordenarPorPadrao: 'codigo',
    placeholderBusca: 'Código ou descrição',
    permiteInativar: true,
    colunas: [
      { campo: 'codigo', titulo: 'CSOSN', tipo: 'inteiro' },
      { campo: 'descricao', titulo: 'Descrição' },
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status' },
    ],
    campos: [
      { campo: 'codigo', rotulo: 'CSOSN', tipo: 'inteiro' },
      { campo: 'descricao', rotulo: 'Descrição', largura: 3 },
      { campo: 'entrada', rotulo: 'É entrada (senão saída)', tipo: 'booleano', largura: 2 },
      { campo: 'ativo', rotulo: 'Ativo', tipo: 'booleano' },
      { campo: 'icms', rotulo: 'ICMS', tipo: 'booleano' },
      { campo: 'isento', rotulo: 'Isento', tipo: 'booleano' },
      { campo: 'icmsSubst', rotulo: 'ICMS ST', tipo: 'booleano' },
      { campo: 'ipi', rotulo: 'IPI', tipo: 'booleano' },
    ],
  },
  'situacoes-tributarias': {
    slug: 'situacoes-tributarias',
    endpoint: 'situacoes-tributarias',
    titulo: 'Situação Tributária (ICMS)',
    icone: 'gavel',
    idRotina: 90,
    ordenarPorPadrao: 'codigo',
    placeholderBusca: 'CST ou descrição',
    colunas: [
      { campo: 'codigo', titulo: 'CST' },
      { campo: 'descricao', titulo: 'Descrição' },
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status' },
    ],
    campos: [
      { campo: 'codigo', rotulo: 'CST' },
      { campo: 'descricao', rotulo: 'Descrição', largura: 3 },
      { campo: 'icms', rotulo: 'ICMS próprio', tipo: 'booleano' },
      { campo: 'icmsSubst', rotulo: 'ICMS ST', tipo: 'booleano' },
      { campo: 'ipi', rotulo: 'IPI', tipo: 'booleano' },
      { campo: 'isento', rotulo: 'Isento', tipo: 'booleano' },
      { campo: 'valorIcms', rotulo: 'Soma valor ICMS', tipo: 'booleano' },
    ],
  },
  'categorias': {
    slug: 'categorias',
    endpoint: 'categorias',
    titulo: 'Categorias',
    icone: 'category',
    idRotina: 15,
    ordenarPorPadrao: 'descricao',
    placeholderBusca: 'Código ou descrição',
    colunas: [
      { campo: 'codigo', titulo: 'Código' },
      { campo: 'descricao', titulo: 'Descrição' },
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status' },
    ],
    campos: [
      { campo: 'codigo', rotulo: 'Código' },
      { campo: 'descricao', rotulo: 'Descrição', largura: 3 },
      { campo: 'observacao', rotulo: 'Observação', tipo: 'textarea', largura: 4 },
    ],
  },
  'status': {
    slug: 'status',
    endpoint: 'status',
    titulo: 'Status',
    icone: 'flag',
    idRotina: 92,
    ordenarPorPadrao: 'descricao',
    placeholderBusca: 'Código ou descrição',
    colunas: [
      { campo: 'rotinaNome', titulo: 'Rotina' },
      { campo: 'codigo', titulo: 'Código' },
      { campo: 'descricao', titulo: 'Descrição' },
    ],
    campos: [
      { campo: 'idRotina', rotulo: 'Rotina', tipo: 'select', lookup: 'rotinas', largura: 2 },
      { campo: 'codigo', rotulo: 'Código' },
      { campo: 'descricao', rotulo: 'Descrição', largura: 3 },
      { campo: 'cor', rotulo: 'Cor (VB6, ex.: &H000000)' },
      { campo: 'fontName', rotulo: 'Fonte' },
      { campo: 'size', rotulo: 'Tamanho', tipo: 'numero' },
      { campo: 'weight', rotulo: 'Peso', tipo: 'numero' },
      { campo: 'bold', rotulo: 'Negrito', tipo: 'booleano' },
      { campo: 'italic', rotulo: 'Itálico', tipo: 'booleano' },
      { campo: 'strike', rotulo: 'Riscado (inativo)', tipo: 'booleano' },
      { campo: 'underline', rotulo: 'Sublinhado', tipo: 'booleano' },
    ],
  },
  // --- Cadastros auxiliares genéricos (backend dirigido por metadados: /api/aux/{slug}) ---
  'formas-pagamento': {
    slug: 'formas-pagamento',
    endpoint: 'aux/formas-pagamento',
    titulo: 'Formas de Pagamento',
    icone: 'payment',
    ordenarPorPadrao: 'descricao',
    placeholderBusca: 'Código, sigla ou descrição',
    colunas: [
      { campo: 'codigo', titulo: 'Código' },
      { campo: 'sigla', titulo: 'Sigla' },
      { campo: 'descricao', titulo: 'Descrição' },
    ],
    campos: [
      { campo: 'codigo', rotulo: 'Código' },
      { campo: 'sigla', rotulo: 'Sigla' },
      { campo: 'descricao', rotulo: 'Descrição', largura: 2 },
      { campo: 'parcelas', rotulo: 'Parcela (S/N)' },
    ],
  },
  'formulas-pagamento': {
    slug: 'formulas-pagamento',
    endpoint: 'aux/formulas-pagamento',
    titulo: 'Fórmulas de Pagamento',
    icone: 'functions',
    ordenarPorPadrao: 'descricao',
    placeholderBusca: 'Código ou descrição',
    colunas: [
      { campo: 'codigo', titulo: 'Código' },
      { campo: 'descricao', titulo: 'Descrição' },
    ],
    campos: [
      { campo: 'codigo', rotulo: 'Código' },
      { campo: 'descricao', rotulo: 'Descrição', largura: 2 },
      { campo: 'acrescimo', rotulo: 'Acréscimo %', tipo: 'numero' },
      { campo: 'observacao', rotulo: 'Observação', tipo: 'textarea', largura: 4 },
    ],
  },
  'bancos': {
    slug: 'bancos',
    endpoint: 'aux/bancos',
    titulo: 'Bancos',
    icone: 'account_balance',
    ordenarPorPadrao: 'descricao',
    placeholderBusca: 'Código ou nome',
    colunas: [
      { campo: 'codigo', titulo: 'Código' },
      { campo: 'descricao', titulo: 'Banco' },
    ],
    campos: [
      { campo: 'codigo', rotulo: 'Código' },
      { campo: 'descricao', rotulo: 'Banco', largura: 3 },
    ],
  },
  'ufs': {
    slug: 'ufs',
    endpoint: 'aux/ufs',
    titulo: 'Unidades Federativas (UF)',
    icone: 'map',
    ordenarPorPadrao: 'sigla',
    placeholderBusca: 'Sigla ou nome',
    colunas: [
      { campo: 'sigla', titulo: 'UF' },
      { campo: 'descricao', titulo: 'Estado' },
      { campo: 'regiao', titulo: 'Região' },
      { campo: 'icmsAliquota', titulo: 'ICMS %', tipo: 'numero' },
    ],
    campos: [
      { campo: 'sigla', rotulo: 'UF (sigla)' },
      { campo: 'descricao', rotulo: 'Estado', largura: 2 },
      { campo: 'regiao', rotulo: 'Região' },
      { campo: 'icmsAliquota', rotulo: 'Alíquota ICMS %', tipo: 'numero' },
      { campo: 'observacao', rotulo: 'Observação', tipo: 'textarea', largura: 4 },
    ],
  },
  'meios-contato': {
    slug: 'meios-contato',
    endpoint: 'aux/meios-contato',
    titulo: 'Meios de Contato',
    icone: 'contact_phone',
    ordenarPorPadrao: 'descricao',
    placeholderBusca: 'Código ou descrição',
    colunas: [
      { campo: 'codigo', titulo: 'Código' },
      { campo: 'descricao', titulo: 'Descrição' },
    ],
    campos: [
      { campo: 'codigo', rotulo: 'Código' },
      { campo: 'descricao', rotulo: 'Descrição', largura: 3 },
    ],
  },
  'incisos': {
    slug: 'incisos',
    endpoint: 'aux/incisos',
    titulo: 'Incisos',
    icone: 'subject',
    ordenarPorPadrao: 'codigo',
    placeholderBusca: 'Código ou descrição',
    colunas: [
      { campo: 'codigo', titulo: 'Código' },
      { campo: 'descricao', titulo: 'Descrição' },
    ],
    campos: [
      { campo: 'codigo', rotulo: 'Código' },
      { campo: 'descricao', rotulo: 'Descrição', tipo: 'textarea', largura: 4 },
    ],
  },
  'ncm': {
    slug: 'ncm',
    endpoint: 'aux/ncm',
    titulo: 'NCM',
    icone: 'qr_code',
    ordenarPorPadrao: 'codigo',
    placeholderBusca: 'Código ou descrição',
    colunas: [
      { campo: 'codigo', titulo: 'NCM' },
      { campo: 'descricao', titulo: 'Descrição' },
      { campo: 'aliquota', titulo: 'Alíq.', tipo: 'numero' },
    ],
    campos: [
      { campo: 'codigo', rotulo: 'NCM' },
      { campo: 'descricao', rotulo: 'Descrição', largura: 3 },
      { campo: 'aliquota', rotulo: 'Alíquota %', tipo: 'numero' },
      { campo: 'observacao', rotulo: 'Observação', tipo: 'textarea', largura: 4 },
    ],
  },
  'comissoes': {
    slug: 'comissoes',
    endpoint: 'aux/comissoes',
    titulo: 'Comissões',
    icone: 'percent',
    ordenarPorPadrao: 'descricao',
    placeholderBusca: 'Código ou descrição',
    colunas: [
      { campo: 'codigo', titulo: 'Código' },
      { campo: 'descricao', titulo: 'Descrição' },
      { campo: 'comissao', titulo: 'Comissão %', tipo: 'numero' },
    ],
    campos: [
      { campo: 'codigo', rotulo: 'Código' },
      { campo: 'descricao', rotulo: 'Descrição', largura: 3 },
      { campo: 'comissao', rotulo: 'Comissão %', tipo: 'numero' },
      { campo: 'margemMin', rotulo: 'Margem mín %', tipo: 'numero' },
      { campo: 'margemMax', rotulo: 'Margem máx %', tipo: 'numero' },
    ],
  },
  'sittrib-pis': {
    slug: 'sittrib-pis', endpoint: 'aux/sittrib-pis', titulo: 'Situação Tributária (PIS)', icone: 'gavel',
    ordenarPorPadrao: 'codigo', placeholderBusca: 'CST ou descrição',
    colunas: [{ campo: 'codigo', titulo: 'CST' }, { campo: 'descricao', titulo: 'Descrição' }],
    campos: [
      { campo: 'codigo', rotulo: 'CST' },
      { campo: 'descricao', rotulo: 'Descrição', tipo: 'textarea', largura: 4 },
      { campo: 'valor', rotulo: 'Soma valor (S/N)' },
    ],
  },
  'sittrib-cofins': {
    slug: 'sittrib-cofins', endpoint: 'aux/sittrib-cofins', titulo: 'Situação Tributária (COFINS)', icone: 'gavel',
    ordenarPorPadrao: 'codigo', placeholderBusca: 'CST ou descrição',
    colunas: [{ campo: 'codigo', titulo: 'CST' }, { campo: 'descricao', titulo: 'Descrição' }],
    campos: [
      { campo: 'codigo', rotulo: 'CST' },
      { campo: 'descricao', rotulo: 'Descrição', tipo: 'textarea', largura: 4 },
      { campo: 'valor', rotulo: 'Soma valor (S/N)' },
    ],
  },
  'sittrib-ipi': {
    slug: 'sittrib-ipi', endpoint: 'aux/sittrib-ipi', titulo: 'Situação Tributária (IPI)', icone: 'gavel',
    ordenarPorPadrao: 'codigo', placeholderBusca: 'CST ou descrição',
    colunas: [{ campo: 'codigo', titulo: 'CST' }, { campo: 'descricao', titulo: 'Descrição' }],
    campos: [
      { campo: 'codigo', rotulo: 'CST' },
      { campo: 'descricao', rotulo: 'Descrição', tipo: 'textarea', largura: 4 },
      { campo: 'valor', rotulo: 'Soma valor (S/N)' },
    ],
  },
  'cnae': {
    slug: 'cnae', endpoint: 'aux/cnae', titulo: 'CNAE', icone: 'badge',
    ordenarPorPadrao: 'codigo', placeholderBusca: 'Código ou descrição',
    colunas: [{ campo: 'codigo', titulo: 'Código' }, { campo: 'descricao', titulo: 'Descrição' }],
    campos: [
      { campo: 'codigo', rotulo: 'Código' },
      { campo: 'descricao', rotulo: 'Descrição', largura: 3 },
      { campo: 'observacao', rotulo: 'Observação', tipo: 'textarea', largura: 4 },
    ],
  },
  'areas-atividade': {
    slug: 'areas-atividade', endpoint: 'aux/areas-atividade', titulo: 'Áreas de Atividade', icone: 'work',
    ordenarPorPadrao: 'descricao', placeholderBusca: 'Código ou descrição',
    colunas: [
      { campo: 'codigo', titulo: 'Código' },
      { campo: 'descricao', titulo: 'Descrição' },
    ],
    campos: [
      { campo: 'codigo', rotulo: 'Código' },
      { campo: 'descricao', rotulo: 'Descrição', largura: 4 },
    ],
  },
  'grupos-atividade': {
    slug: 'grupos-atividade', endpoint: 'aux/grupos-atividade', titulo: 'Grupos de Atividade', icone: 'category',
    ordenarPorPadrao: 'descricao', placeholderBusca: 'Código ou descrição',
    colunas: [
      { campo: 'codigo', titulo: 'Código' },
      { campo: 'descricao', titulo: 'Descrição' },
    ],
    campos: [
      { campo: 'codigo', rotulo: 'Código' },
      { campo: 'descricao', rotulo: 'Descrição', largura: 4 },
    ],
  },
  'documentos-fiscais': {
    slug: 'documentos-fiscais', endpoint: 'aux/documentos-fiscais', titulo: 'Documentos Fiscais', icone: 'description',
    ordenarPorPadrao: 'descricao', placeholderBusca: 'Código ou descrição',
    colunas: [
      { campo: 'descricao', titulo: 'Documento' },
      { campo: 'competencia', titulo: 'Competência' },
      { campo: 'valorRecolhimento', titulo: 'Valor', tipo: 'moeda' },
    ],
    campos: [
      { campo: 'codigo', rotulo: 'Código' },
      { campo: 'descricao', rotulo: 'Documento', largura: 3 },
      { campo: 'competencia', rotulo: 'Competência (MM/AAAA)' },
      { campo: 'valorOriginal', rotulo: 'Valor original', tipo: 'moeda' },
      { campo: 'valorRecolhimento', rotulo: 'Valor recolhimento', tipo: 'moeda' },
      { campo: 'observacao', rotulo: 'Observação', tipo: 'textarea', largura: 4 },
    ],
  },
  'naturezas': {
    slug: 'naturezas',
    endpoint: 'naturezas',
    titulo: 'Naturezas de Operação',
    icone: 'swap_horiz',
    ordenarPorPadrao: 'nome',
    placeholderBusca: 'CFOP ou natureza',
    permiteInativar: true,
    colunas: [
      { campo: 'cfop', titulo: 'CFOP' },
      { campo: 'nome', titulo: 'Natureza' },
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status' },
    ],
    campos: [
      { campo: 'cfop', rotulo: 'CFOP' },
      { campo: 'idUf', rotulo: 'UF (id)', tipo: 'inteiro' },
      { campo: 'csosn', rotulo: 'CSOSN', tipo: 'inteiro' },
      { campo: 'nome', rotulo: 'Natureza', largura: 4 },
      { campo: 'observacao', rotulo: 'Observação', tipo: 'textarea', largura: 4 },
      { campo: 'ativo', rotulo: 'Ativo', tipo: 'booleano' },
      { campo: 'entrada', rotulo: 'Entrada', tipo: 'booleano' },
      { campo: 'saida', rotulo: 'Saída', tipo: 'booleano' },
      { campo: 'estoque', rotulo: 'Move estoque', tipo: 'booleano' },
      { campo: 'icms', rotulo: 'ICMS', tipo: 'booleano' },
      { campo: 'iSubst', rotulo: 'ICMS ST', tipo: 'booleano' },
      { campo: 'pis', rotulo: 'PIS', tipo: 'booleano' },
      { campo: 'cofins', rotulo: 'COFINS', tipo: 'booleano' },
      // Colunas do motor fiscal/contábil (auditoria gap #3/#9).
      { campo: 'idTransContabil', rotulo: 'Transação contábil (id)', tipo: 'inteiro' },
      { campo: 'idNatureza2', rotulo: 'Natureza 2 / CFOP2 (id)', tipo: 'inteiro' },
      { campo: 'geraLote', rotulo: 'Gera lote', tipo: 'booleano' },
      { campo: 'controlaRemessa', rotulo: 'Controla remessa', tipo: 'booleano' },
      { campo: 'custo', rotulo: 'Afeta custo', tipo: 'booleano' },
      { campo: 'result', rotulo: 'Afeta resultado', tipo: 'booleano' },
      { campo: 'cReceber', rotulo: 'Gera a receber', tipo: 'booleano' },
      { campo: 'cPagar', rotulo: 'Gera a pagar', tipo: 'booleano' },
    ],
  },
  'plano-contas': {
    slug: 'plano-contas',
    endpoint: 'aux/plano-contas',
    titulo: 'Plano de Contas',
    icone: 'account_tree',
    ordenarPorPadrao: 'codigo',
    placeholderBusca: 'Código ou descrição',
    colunas: [
      { campo: 'codigo', titulo: 'Código' },
      { campo: 'descricao', titulo: 'Descrição' },
      { campo: 'saldoInicial', titulo: 'Saldo inicial', tipo: 'moeda' },
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status' },
    ],
    campos: [
      { campo: 'codigo', rotulo: 'Código', largura: 1 },
      { campo: 'descricao', rotulo: 'Descrição', largura: 3 },
      { campo: 'idNatureza', rotulo: 'Natureza', tipo: 'select', largura: 2,
        opcoes: [{ id: 1, descricao: 'Sintética' }, { id: 2, descricao: 'Analítica' }] },
      { campo: 'idStatus', rotulo: 'Status', tipo: 'select', largura: 2,
        opcoes: [{ id: 1, descricao: 'Ativo' }, { id: 2, descricao: 'Inativo' }] },
      { campo: 'idCategoria', rotulo: 'Grupo referencial', tipo: 'select', lookup: 'contas-referenciais', largura: 2 },
      { campo: 'saldoInicial', rotulo: 'Saldo inicial', tipo: 'moeda', largura: 2 },
    ],
  },
  'transacoes-contabeis': {
    slug: 'transacoes-contabeis',
    endpoint: 'aux/transacoes-contabeis',
    titulo: 'Transações Contábeis',
    icone: 'swap_vert',
    ordenarPorPadrao: 'codigo',
    placeholderBusca: 'Código ou descrição',
    colunas: [
      { campo: 'codigo', titulo: 'Código' },
      { campo: 'descricao', titulo: 'Descrição' },
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status' },
    ],
    campos: [
      { campo: 'codigo', rotulo: 'Código', largura: 1 },
      { campo: 'descricao', rotulo: 'Descrição', largura: 3 },
      { campo: 'idContaDeb', rotulo: 'Conta débito', tipo: 'select', lookup: 'contas-analiticas', largura: 2 },
      { campo: 'idContaCred', rotulo: 'Conta crédito', tipo: 'select', lookup: 'contas-analiticas', largura: 2 },
      { campo: 'saida', rotulo: 'Saída (S/N)', largura: 1 },
      { campo: 'entrada', rotulo: 'Entrada (S/N)', largura: 1 },
      { campo: 'idStatus', rotulo: 'Status', tipo: 'select', lookup: 'status', largura: 2 },
    ],
  },
};

export function obterCadastro(slug: string | null | undefined): CadastroDef | undefined {
  return slug ? CADASTROS[slug] : undefined;
}
