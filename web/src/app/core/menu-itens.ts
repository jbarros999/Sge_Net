/**
 * Mapeamento das telas já implementadas no SGe.net. O caption e a ordem dos itens com
 * rotina vêm do banco (_cad_rotinas); aqui ficam só rota + ícone por idRotina. As telas
 * sem rotina no legado (CSOSN/Naturezas/ModBcSt) são encaixadas manualmente num grupo.
 */
export interface ItemMenu {
  rota: string;
  rotulo: string;
  icone: string;
  ordem: number;
}

/** idRotina (_cad_rotinas) → tela pronta (rota + ícone). Caption/ordem vêm do banco. */
export const TELAS_POR_ROTINA: Record<number, { rota: string; icone: string }> = {
  12: { rota: '/produtos', icone: 'inventory_2' },
  48: { rota: '/usuarios', icone: 'manage_accounts' },
  98: { rota: '/correntistas', icone: 'contacts' },
  117: { rota: '/empresas', icone: 'business' },
  17: { rota: '/pedidos-saida', icone: 'receipt_long' },
  53: { rota: '/pedidos-entrada', icone: 'shopping_cart' },
  132: { rota: '/entradas', icone: 'local_shipping' },
  19: { rota: '/contas-receber', icone: 'request_quote' },
  18: { rota: '/contas-pagar', icone: 'payments' },
  75: { rota: '/cheques', icone: 'request_quote' },
  22: { rota: '/notas', icone: 'description' },
  16: { rota: '/tabelas/unidades', icone: 'straighten' },
  92: { rota: '/tabelas/status', icone: 'flag' },
  15: { rota: '/tabelas/categorias', icone: 'category' },
  90: { rota: '/tabelas/situacoes-tributarias', icone: 'gavel' },
  79: { rota: '/tabelas-preco', icone: 'sell' },
  59: { rota: '/comissoes/apuracao', icone: 'percent' },
  123: { rota: '/composicoes', icone: 'science' },
  124: { rota: '/producoes', icone: 'precision_manufacturing' },
  125: { rota: '/lotes', icone: 'inventory' },
  29: { rota: '/estoque', icone: 'inventory_2' },
};

/**
 * Telas sem rotina no legado → encaixadas por Chave da tela.
 * `apenasAdmin` esconde o item de quem não é acessoTotal (ex.: Permissões).
 */
// Telas sem rota mapeada por idRotina no front. `idRotina` (quando há) GATEIA o item pela permissão
// (igual aos itens com rotina); sem rotina no legado (CSOSN/ModBcST/UF — auxiliares de NF-e) → apenasAdmin.
export const ITENS_SEM_ROTINA: (ItemMenu & { tela: string; apenasAdmin?: boolean; idRotina?: number })[] = [
  { tela: 'Tabelas', rota: '/tabelas/csosn', rotulo: 'CSOSN (Simples)', icone: 'receipt_long', ordem: 80, apenasAdmin: true },
  { tela: 'Tabelas', rota: '/tabelas/naturezas', rotulo: 'Naturezas de Operação', icone: 'swap_horiz', ordem: 81, idRotina: 40 },
  { tela: 'Tabelas', rota: '/tabelas/modalidades-bcst', rotulo: 'Modalidade BC ST', icone: 'receipt_long', ordem: 82, apenasAdmin: true },
  { tela: 'Tabelas', rota: '/tabelas/formas-pagamento', rotulo: 'Formas de Pagamento', icone: 'payment', ordem: 83, idRotina: 32 },
  { tela: 'Tabelas', rota: '/tabelas/formulas-pagamento', rotulo: 'Fórmulas de Pagamento', icone: 'functions', ordem: 84, idRotina: 33 },
  { tela: 'Tabelas', rota: '/tabelas/bancos', rotulo: 'Bancos', icone: 'account_balance', ordem: 85, idRotina: 37 },
  { tela: 'Tabelas', rota: '/tabelas/ufs', rotulo: 'Unidades Federativas', icone: 'map', ordem: 86, apenasAdmin: true },
  { tela: 'Tabelas', rota: '/tabelas/meios-contato', rotulo: 'Meios de Contato', icone: 'contact_phone', ordem: 87, idRotina: 80 },
  { tela: 'Tabelas', rota: '/tabelas/incisos', rotulo: 'Incisos', icone: 'subject', ordem: 88, idRotina: 102 },
  { tela: 'Tabelas', rota: '/tabelas/ncm', rotulo: 'NCM', icone: 'qr_code', ordem: 89, idRotina: 108 },
  { tela: 'Tabelas', rota: '/tabelas/comissoes', rotulo: 'Comissões', icone: 'percent', ordem: 90, idRotina: 59 },
  { tela: 'Tabelas', rota: '/tabelas/sittrib-pis', rotulo: 'Sit. Tributária (PIS)', icone: 'gavel', ordem: 91, idRotina: 128 },
  { tela: 'Tabelas', rota: '/tabelas/sittrib-cofins', rotulo: 'Sit. Tributária (COFINS)', icone: 'gavel', ordem: 92, idRotina: 126 },
  { tela: 'Tabelas', rota: '/tabelas/sittrib-ipi', rotulo: 'Sit. Tributária (IPI)', icone: 'gavel', ordem: 93, idRotina: 127 },
  { tela: 'Tabelas', rota: '/tabelas/cnae', rotulo: 'CNAE', icone: 'badge', ordem: 94, idRotina: 113 },
  { tela: 'Financeiro', rota: '/tabelas/documentos-fiscais', rotulo: 'Documentos Fiscais', icone: 'description', ordem: 50, idRotina: 7 },
  { tela: 'Tabelas', rota: '/tabelas/areas-atividade', rotulo: 'Áreas de Atividade', icone: 'work', ordem: 95, idRotina: 36 },
  { tela: 'Tabelas', rota: '/tabelas/grupos-atividade', rotulo: 'Grupos de Atividade', icone: 'category', ordem: 96, apenasAdmin: true },
  { tela: 'Configuracoes', rota: '/grupos-acesso', rotulo: 'Grupos de Acesso', icone: 'groups', ordem: 10, apenasAdmin: true },
  { tela: 'Configuracoes', rota: '/usuarios-perfis', rotulo: 'Usuários × Perfis', icone: 'manage_accounts', ordem: 11, apenasAdmin: true },
  // Relatórios (grupo Impressões do legado, rotina 8).
  { tela: 'Impressoes', rota: '/relatorios/estoque-posicao', rotulo: 'Estoque — Posição', icone: 'inventory_2', ordem: 10, idRotina: 8 },
  { tela: 'Impressoes', rota: '/relatorios/estoque-movimento', rotulo: 'Estoque — Movimento', icone: 'sync_alt', ordem: 11, idRotina: 8 },
  { tela: 'Impressoes', rota: '/relatorios/boletim-producao', rotulo: 'Boletim de Produção', icone: 'precision_manufacturing', ordem: 12, idRotina: 8 },
  // Contábil (Fase 6) — cadastros + razonete. Sem rotina mapeada no legado → apenasAdmin.
  { tela: 'Financeiro', rota: '/tabelas/plano-contas', rotulo: 'Plano de Contas', icone: 'account_tree', ordem: 60, apenasAdmin: true },
  { tela: 'Financeiro', rota: '/tabelas/transacoes-contabeis', rotulo: 'Transações Contábeis', icone: 'swap_vert', ordem: 61, apenasAdmin: true },
  { tela: 'Impressoes', rota: '/contabil/razonete', rotulo: 'Razonete (Contábil)', icone: 'account_balance', ordem: 20, apenasAdmin: true },
  { tela: 'Financeiro', rota: '/contabil/lancamentos', rotulo: 'Lançamentos Contábeis', icone: 'post_add', ordem: 62, apenasAdmin: true },
  { tela: 'Impressoes', rota: '/contabil/balancete', rotulo: 'Balancete', icone: 'balance', ordem: 21, apenasAdmin: true },
  { tela: 'Impressoes', rota: '/contabil/plano', rotulo: 'Plano de Contas (árvore)', icone: 'account_tree', ordem: 22, apenasAdmin: true },
  // Apuração Fiscal (ICMS/IPI) — lê o livro fiscal. Sem rotina mapeada → apenasAdmin (dado fiscal sensível).
  { tela: 'Impressoes', rota: '/fiscal/apuracao', rotulo: 'Apuração Fiscal (ICMS/IPI)', icone: 'receipt_long', ordem: 23, apenasAdmin: true },
];
