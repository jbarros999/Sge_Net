using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SGe.Net.Domain.Cadastros;
using SGe.Net.Domain.Cheques;
using SGe.Net.Domain.Correntistas;
using SGe.Net.Domain.Dashboard;
using SGe.Net.Infrastructure.Dashboard;
using SGe.Net.Domain.Contabil;
using SGe.Net.Infrastructure.Contabil;
using SGe.Net.Domain.Acessos;
using SGe.Net.Infrastructure.Acessos;
using SGe.Net.Domain.Empresas;
using SGe.Net.Domain.Entradas;
using SGe.Net.Domain.Estoque;
using SGe.Net.Domain.Nfe;
using SGe.Net.Domain.Financeiro;
using SGe.Net.Domain.Fiscal;
using SGe.Net.Domain.Lookups;
using SGe.Net.Domain.Menu;
using SGe.Net.Domain.NotasFiscais;
using SGe.Net.Domain.Pedidos;
using SGe.Net.Domain.Precos;
using SGe.Net.Domain.Producao;
using SGe.Net.Domain.Produtos;
using SGe.Net.Domain.Usuarios;
using SGe.Net.Application.Auth;
using SGe.Net.Infrastructure.Cadastros;
using SGe.Net.Infrastructure.Correntistas;
using SGe.Net.Infrastructure.Estoque;
using SGe.Net.Infrastructure.Financeiro;
using SGe.Net.Infrastructure.Fiscal;
using SGe.Net.Domain.Integracoes;
using SGe.Net.Infrastructure.Integracoes;
using SGe.Net.Infrastructure.Lookups;
using SGe.Net.Infrastructure.Menu;
using SGe.Net.Infrastructure.Empresas;
using SGe.Net.Infrastructure.Nfe;
using SGe.Net.Infrastructure.NotasFiscais;
using SGe.Net.Application.CadastrosAux;
using SGe.Net.Infrastructure.Cheques;
using SGe.Net.Domain.Comissoes;
using SGe.Net.Infrastructure.CadastrosAux;
using SGe.Net.Infrastructure.Comissoes;
using SGe.Net.Application.Relatorios;
using SGe.Net.Infrastructure.Entradas;
using SGe.Net.Infrastructure.Pedidos;
using SGe.Net.Infrastructure.Precos;
using SGe.Net.Infrastructure.Relatorios;
using SGe.Net.Infrastructure.Producao;
using SGe.Net.Application.Nfe;
using SGe.Net.Infrastructure.Produtos;
using SGe.Net.Infrastructure.Usuarios;

namespace SGe.Net.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registra a Infrastructure. A connection string vem de configuração
    /// (User Secrets em dev, variável de ambiente/secret manager em produção) — nunca hardcoded.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string conn = configuration.GetConnectionString("SgeSelect")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:SgeSelect não configurada. " +
                "Defina via 'dotnet user-secrets' (dev) ou variável de ambiente (prod).");

        services.AddScoped<IRegrasFiscaisRepository>(_ => new RegrasFiscaisRepository(conn));
        services.AddScoped<IProdutoRepository>(_ => new ProdutoRepository(conn));
        services.AddScoped<ILookupRepository>(_ => new LookupRepository(conn));
        services.AddScoped<IModalidadeBcStRepository>(_ => new ModalidadeBcStRepository(conn));
        services.AddScoped<IUnidadeRepository>(_ => new UnidadeRepository(conn));
        services.AddScoped<ICsosnRepository>(_ => new CsosnRepository(conn));
        services.AddScoped<ISituacaoTributariaRepository>(_ => new SituacaoTributariaRepository(conn));
        services.AddScoped<ICategoriaRepository>(_ => new CategoriaRepository(conn));
        services.AddScoped<IStatusCadastroRepository>(_ => new StatusCadastroRepository(conn));
        services.AddScoped<INaturezaRepository>(_ => new NaturezaRepository(conn));
        services.AddScoped<IMenuRepository>(_ => new MenuRepository(conn));
        services.AddScoped<IUsuarioRepository>(sp => new UsuarioRepository(
            conn, sp.GetRequiredService<SGe.Net.Domain.Common.IEmpresaAtual>()));
        services.AddScoped<ICorrentistaRepository>(_ => new CorrentistaRepository(conn));
        services.AddScoped<IPedidoRepository>(sp => new PedidoRepository(
            conn, sp.GetRequiredService<SGe.Net.Domain.Common.IEmpresaAtual>()));
        // Parâmetros contábeis (seção "Contabil") — contas de ajuste de desconto/juros nascem 0 (desligado).
        var cont = configuration.GetSection(ContabilOptions.Secao);
        var contabil = new ContabilOptions
        {
            StatusLancto = int.TryParse(cont["StatusLancto"], out var sl) ? sl : 135,
            IdEmpresa = int.TryParse(cont["IdEmpresa"], out var cie) ? cie : 24,
            DescontoReceberDeb = int.TryParse(cont["DescontoReceberDeb"], out var v1) ? v1 : 0,
            DescontoReceberCred = int.TryParse(cont["DescontoReceberCred"], out var v2) ? v2 : 0,
            DescontoReceberTrans = int.TryParse(cont["DescontoReceberTrans"], out var v3) ? v3 : 0,
            DescontoPagarDeb = int.TryParse(cont["DescontoPagarDeb"], out var v4) ? v4 : 0,
            DescontoPagarCred = int.TryParse(cont["DescontoPagarCred"], out var v5) ? v5 : 0,
            DescontoPagarTrans = int.TryParse(cont["DescontoPagarTrans"], out var v6) ? v6 : 0,
            JurosReceberDeb = int.TryParse(cont["JurosReceberDeb"], out var v7) ? v7 : 0,
            JurosReceberCred = int.TryParse(cont["JurosReceberCred"], out var v8) ? v8 : 0,
            JurosReceberTrans = int.TryParse(cont["JurosReceberTrans"], out var v9) ? v9 : 0,
            JurosPagarDeb = int.TryParse(cont["JurosPagarDeb"], out var v10) ? v10 : 0,
            JurosPagarCred = int.TryParse(cont["JurosPagarCred"], out var v11) ? v11 : 0,
            JurosPagarTrans = int.TryParse(cont["JurosPagarTrans"], out var v12) ? v12 : 0,
        };
        services.AddSingleton(contabil);
        services.AddScoped<IContaRepository>(sp => new ContaRepository(
            conn, contabil, sp.GetRequiredService<SGe.Net.Domain.Common.IEmpresaAtual>()));
        services.AddScoped<IEstoqueRepository>(_ => new EstoqueRepository(conn));
        services.AddScoped<INotaFiscalRepository>(_ => new NotaFiscalRepository(conn, contabil));
        services.AddScoped<IEmpresaRepository>(sp => new EmpresaRepository(
            conn, sp.GetRequiredService<SGe.Net.Domain.Common.IEmpresaAtual>()));
        services.AddScoped<INfeRepository>(_ => new NfeRepository(conn));
        services.AddScoped<IComposicaoRepository>(_ => new ComposicaoRepository(conn));
        services.AddScoped<ILoteRepository>(_ => new LoteRepository(conn));
        services.AddScoped<IProducaoRepository>(_ => new ProducaoRepository(conn));
        services.AddScoped<ICadastroAuxRepository>(_ => new CadastroAuxRepository(conn));
        services.AddScoped<ITabelaPrecoRepository>(_ => new TabelaPrecoRepository(conn));
        services.AddScoped<IComissaoApuracaoRepository>(_ => new ComissaoApuracaoRepository(conn));
        services.AddScoped<IRelatorioRepository>(_ => new RelatorioRepository(conn));
        services.AddScoped<IApuracaoFiscalRepository>(_ => new ApuracaoFiscalRepository(conn));
        services.AddScoped<IEntradaRepository>(_ => new EntradaRepository(conn));
        services.AddScoped<IChequeRepository>(_ => new ChequeRepository(conn));
        services.AddScoped<IDashboardRepository>(_ => new DashboardRepository(conn));
        services.AddScoped<IGrupoAcessoRepository>(_ => new GrupoAcessoRepository(conn));
        services.AddScoped<IContabilRepository>(_ => new ContabilRepository(conn, contabil));
        services.AddSingleton<ISenhaHasher, SenhaHasher>();

        // Integração externa: consulta de CNPJ (Receita Federal via BrasilAPI). HttpClient único reutilizado.
        services.AddSingleton<IConsultaCnpjService>(_ =>
            new BrasilApiCnpjService(new HttpClient { Timeout = TimeSpan.FromSeconds(12) }));

        // NF-e: opções (seção "Nfe") + provedor (stub de homologação por padrão).
        var nfe = configuration.GetSection(NfeOptions.Secao);
        var nfeOptions = new NfeOptions
        {
            IdEmpresa = int.TryParse(nfe["IdEmpresa"], out var ie) ? ie : 24,
            Ambiente = int.TryParse(nfe["Ambiente"], out var am) ? am : 2,
            Serie = int.TryParse(nfe["Serie"], out var se) ? se : 1,
            Provider = string.IsNullOrWhiteSpace(nfe["Provider"]) ? "stub" : nfe["Provider"]!,
            CertificadoPath = nfe["CertificadoPath"] ?? "",
            CertificadoSenha = nfe["CertificadoSenha"] ?? "",
            CertificadoThumbprint = nfe["CertificadoThumbprint"] ?? "",
        };
        services.AddSingleton(nfeOptions);
        if (string.Equals(nfeOptions.Provider, "zeus", StringComparison.OrdinalIgnoreCase))
            services.AddScoped<INfeProvider>(_ => new ZeusNfeProvider(nfeOptions)); // leiaute oficial + assina/transmite (cert A1)
        else
            services.AddScoped<INfeProvider, StubNfeProvider>(); // homologação simulada (XML oficial via Zeus, sem SEFAZ)
        services.AddSingleton<IDanfeGerador, DanfeGerador>(); // DANFE (PDF) via QuestPDF — stateless
        return services;
    }
}
