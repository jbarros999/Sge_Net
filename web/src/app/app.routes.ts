import { Routes } from '@angular/router';
import { authGuard } from './core/auth.guard';
import { CADASTROS } from './features/cadastros/cadastro-registry';

// Rotas dos cadastros auxiliares (geradas do registro): rota própria por slug, então
// trocar de cadastro recria o componente (sem reuso de estado entre tabelas diferentes).
const rotasCadastros: Routes = Object.values(CADASTROS).flatMap((def) => [
  {
    path: `tabelas/${def.slug}`,
    data: { tipo: def.slug },
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/cadastros/cadastro-lista.component').then((m) => m.CadastroListaComponent),
  },
  {
    path: `tabelas/${def.slug}/novo`,
    data: { tipo: def.slug },
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/cadastros/cadastro-ficha.component').then((m) => m.CadastroFichaComponent),
  },
  {
    path: `tabelas/${def.slug}/:id`,
    data: { tipo: def.slug },
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/cadastros/cadastro-ficha.component').then((m) => m.CadastroFichaComponent),
  },
]);

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () => import('./features/auth/login.component').then((m) => m.LoginComponent),
  },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./app-shell').then((m) => m.AppShell),
    children: [
      {
        path: 'minha-conta/senha',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/auth/alterar-senha.component').then((m) => m.AlterarSenhaComponent),
      },
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'dashboard',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent),
      },
      {
        path: 'produtos',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/produtos/produtos-lista.component').then((m) => m.ProdutosListaComponent),
      },
      {
        path: 'produtos/novo',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/produtos/produtos-ficha.component').then((m) => m.ProdutosFichaComponent),
      },
      {
        path: 'produtos/:id',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/produtos/produtos-ficha.component').then((m) => m.ProdutosFichaComponent),
      },
      {
        path: 'usuarios',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/usuarios/usuarios-lista.component').then((m) => m.UsuariosListaComponent),
      },
      {
        path: 'usuarios/novo',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/usuarios/usuarios-ficha.component').then((m) => m.UsuariosFichaComponent),
      },
      {
        path: 'usuarios/sem-empresa',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/usuarios/usuarios-sem-empresa.component').then((m) => m.UsuariosSemEmpresaComponent),
      },
      {
        path: 'usuarios/:id',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/usuarios/usuarios-ficha.component').then((m) => m.UsuariosFichaComponent),
      },
      {
        path: 'grupos-acesso',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/grupos-acesso/grupos-acesso-lista.component').then((m) => m.GruposAcessoListaComponent),
      },
      {
        path: 'grupos-acesso/novo',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/grupos-acesso/grupos-acesso-ficha.component').then((m) => m.GruposAcessoFichaComponent),
      },
      {
        path: 'grupos-acesso/:id',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/grupos-acesso/grupos-acesso-ficha.component').then((m) => m.GruposAcessoFichaComponent),
      },
      {
        path: 'usuarios-perfis',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/grupos-acesso/usuario-perfil.component').then((m) => m.UsuarioPerfilComponent),
      },
      {
        path: 'correntistas',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/correntistas/correntistas-lista.component').then((m) => m.CorrentistasListaComponent),
      },
      {
        path: 'correntistas/novo',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/correntistas/correntistas-ficha.component').then((m) => m.CorrentistasFichaComponent),
      },
      {
        path: 'correntistas/:id',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/correntistas/correntistas-ficha.component').then((m) => m.CorrentistasFichaComponent),
      },
      {
        path: 'composicoes',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/composicoes/composicoes-lista.component').then((m) => m.ComposicoesListaComponent),
      },
      {
        path: 'composicoes/novo',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/composicoes/composicoes-ficha.component').then((m) => m.ComposicoesFichaComponent),
      },
      {
        path: 'composicoes/:id',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/composicoes/composicoes-ficha.component').then((m) => m.ComposicoesFichaComponent),
      },
      {
        path: 'relatorios/estoque-posicao',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/relatorios/estoque-posicao.component').then((m) => m.EstoquePosicaoComponent),
      },
      {
        path: 'relatorios/estoque-movimento',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/relatorios/estoque-movimento.component').then((m) => m.EstoqueMovimentoComponent),
      },
      {
        path: 'relatorios/boletim-producao',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/relatorios/boletim-producao.component').then((m) => m.BoletimProducaoComponent),
      },
      {
        path: 'comissoes/apuracao',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/comissoes/comissoes-apuracao.component').then((m) => m.ComissoesApuracaoComponent),
      },
      {
        path: 'fiscal/apuracao',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/fiscal/apuracao-fiscal.component').then((m) => m.ApuracaoFiscalComponent),
      },
      {
        path: 'contabil/razonete',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/contabil/razonete.component').then((m) => m.RazoneteComponent),
      },
      {
        path: 'contabil/lancamentos',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/contabil/lancamentos.component').then((m) => m.LancamentosComponent),
      },
      {
        path: 'contabil/balancete',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/contabil/balancete.component').then((m) => m.BalanceteComponent),
      },
      {
        path: 'contabil/plano',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/contabil/plano-arvore.component').then((m) => m.PlanoArvoreComponent),
      },
      {
        path: 'cheques',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/cheques/cheques-lista.component').then((m) => m.ChequesListaComponent),
      },
      {
        path: 'cheques/novo',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/cheques/cheques-ficha.component').then((m) => m.ChequesFichaComponent),
      },
      {
        path: 'cheques/:id',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/cheques/cheques-ficha.component').then((m) => m.ChequesFichaComponent),
      },
      {
        path: 'entradas',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/entradas/entradas-lista.component').then((m) => m.EntradasListaComponent),
      },
      {
        path: 'entradas/novo',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/entradas/entradas-ficha.component').then((m) => m.EntradasFichaComponent),
      },
      {
        path: 'entradas/:id',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/entradas/entradas-ficha.component').then((m) => m.EntradasFichaComponent),
      },
      {
        path: 'empresas',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/empresas/empresas-lista.component').then((m) => m.EmpresasListaComponent),
      },
      {
        path: 'empresas/novo',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/empresas/empresas-ficha.component').then((m) => m.EmpresasFichaComponent),
      },
      {
        path: 'empresas/:id',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/empresas/empresas-ficha.component').then((m) => m.EmpresasFichaComponent),
      },
      {
        path: 'tabelas-preco',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/tabelas-preco/tabelas-preco-lista.component').then((m) => m.TabelasPrecoListaComponent),
      },
      {
        path: 'tabelas-preco/novo',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/tabelas-preco/tabelas-preco-ficha.component').then((m) => m.TabelasPrecoFichaComponent),
      },
      {
        path: 'tabelas-preco/:id',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/tabelas-preco/tabelas-preco-ficha.component').then((m) => m.TabelasPrecoFichaComponent),
      },
      {
        path: 'estoque',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/estoque/estoque-movimento.component').then((m) => m.EstoqueMovimentoComponent),
      },
      {
        path: 'producoes',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/producoes/producoes-lista.component').then((m) => m.ProducoesListaComponent),
      },
      {
        path: 'producoes/novo',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/producoes/producoes-ficha.component').then((m) => m.ProducoesFichaComponent),
      },
      {
        path: 'producoes/:id',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/producoes/producoes-ficha.component').then((m) => m.ProducoesFichaComponent),
      },
      {
        path: 'lotes',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/lotes/lotes-lista.component').then((m) => m.LotesListaComponent),
      },
      {
        path: 'lotes/novo',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/lotes/lotes-ficha.component').then((m) => m.LotesFichaComponent),
      },
      {
        path: 'lotes/:id',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/lotes/lotes-ficha.component').then((m) => m.LotesFichaComponent),
      },
      // Pedidos (Saída rotina 17 / Entrada rotina 53) — mesmo componente, tipo via data.
      ...(['saida', 'entrada'] as const).flatMap((tipo) => {
        const base = tipo === 'entrada' ? 'pedidos-entrada' : 'pedidos-saida';
        return [
          {
            path: base, data: { tipo }, canActivate: [authGuard],
            loadComponent: () => import('./features/pedidos/pedidos-lista.component').then((m) => m.PedidosListaComponent),
          },
          {
            path: `${base}/novo`, data: { tipo }, canActivate: [authGuard],
            loadComponent: () => import('./features/pedidos/pedidos-ficha.component').then((m) => m.PedidosFichaComponent),
          },
          {
            path: `${base}/:id`, data: { tipo }, canActivate: [authGuard],
            loadComponent: () => import('./features/pedidos/pedidos-ficha.component').then((m) => m.PedidosFichaComponent),
          },
        ];
      }),
      // Contas a Receber (19) / a Pagar (18) — mesmo componente, tipo via data.
      ...(['receber', 'pagar'] as const).flatMap((tipo) => {
        const base = tipo === 'pagar' ? 'contas-pagar' : 'contas-receber';
        return [
          {
            path: base, data: { tipo }, canActivate: [authGuard],
            loadComponent: () => import('./features/contas/contas-lista.component').then((m) => m.ContasListaComponent),
          },
          {
            path: `${base}/novo`, data: { tipo }, canActivate: [authGuard],
            loadComponent: () => import('./features/contas/conta-avulsa.component').then((m) => m.ContaAvulsaComponent),
          },
          {
            path: `${base}/:id`, data: { tipo }, canActivate: [authGuard],
            loadComponent: () => import('./features/contas/conta-ficha.component').then((m) => m.ContaFichaComponent),
          },
        ];
      }),
      {
        path: 'notas', canActivate: [authGuard],
        loadComponent: () => import('./features/notas/notas-lista.component').then((m) => m.NotasListaComponent),
      },
      {
        path: 'notas/:id', canActivate: [authGuard],
        loadComponent: () => import('./features/notas/nota-ficha.component').then((m) => m.NotaFichaComponent),
      },
      ...rotasCadastros,
      { path: '**', redirectTo: 'dashboard' },
    ],
  },
];
