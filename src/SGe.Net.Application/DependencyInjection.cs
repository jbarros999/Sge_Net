using Microsoft.Extensions.DependencyInjection;
using SGe.Net.Application.Auth;
using SGe.Net.Application.Correntistas;
using SGe.Net.Application.Dashboard;
using SGe.Net.Application.Acessos;
using SGe.Net.Application.Financeiro;
using SGe.Net.Application.Lookups;
using SGe.Net.Application.Nfe;
using SGe.Net.Application.NotasFiscais;
using SGe.Net.Application.Cheques;
using SGe.Net.Application.Comissoes;
using SGe.Net.Application.Empresas;
using SGe.Net.Application.Entradas;
using SGe.Net.Application.Estoque;
using SGe.Net.Application.Fiscal;
using SGe.Net.Application.Pedidos;
using SGe.Net.Application.Precos;
using SGe.Net.Application.Producao;
using SGe.Net.Application.Relatorios;
using SGe.Net.Application.Produtos;
using SGe.Net.Application.Usuarios;

namespace SGe.Net.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ProdutoService>();
        services.AddScoped<LookupService>();
        services.AddScoped<AuthService>();
        services.AddScoped<UsuarioService>();
        services.AddScoped<CorrentistaService>();
        services.AddScoped<PedidoService>();
        services.AddScoped<ContaService>();
        services.AddScoped<NotaFiscalService>();
        services.AddScoped<NfeService>();
        services.AddScoped<ComposicaoService>();
        services.AddScoped<LoteService>();
        services.AddScoped<ProducaoService>();
        services.AddScoped<TabelaPrecoService>();
        services.AddScoped<ComissaoService>();
        services.AddScoped<RelatorioService>();
        services.AddScoped<ApuracaoFiscalService>();
        services.AddScoped<EmpresaService>();
        services.AddScoped<EntradaService>();
        services.AddScoped<EstoqueService>();
        services.AddScoped<ChequeService>();
        services.AddScoped<DashboardService>();
        services.AddScoped<GrupoAcessoService>();
        services.AddScoped<Contabil.ContabilService>();
        return services;
    }
}
