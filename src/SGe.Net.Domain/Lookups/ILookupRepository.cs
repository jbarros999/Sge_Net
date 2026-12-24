namespace SGe.Net.Domain.Lookups;

/// <summary>
/// Lookups que alimentam os combos/autocompletes da ficha de Produto.
/// Status e Categorias são multi-rotina no SGe; aqui filtram pela rotina de Produtos.
/// </summary>
public interface ILookupRepository
{
    /// <summary>Status da rotina de Produtos (cad_status, idRotina da rotina de produtos).</summary>
    Task<IReadOnlyList<ItemLookup>> StatusProdutoAsync(CancellationToken ct = default);

    /// <summary>Categorias de Produtos (cad_categorias, idRoot da rotina de produtos).</summary>
    Task<IReadOnlyList<ItemLookup>> CategoriasProdutoAsync(CancellationToken ct = default);

    /// <summary>Unidades de medida (cad_unidades) — "SIGLA - Descrição".</summary>
    Task<IReadOnlyList<ItemLookup>> UnidadesAsync(CancellationToken ct = default);

    /// <summary>Situações tributárias (tab_sittrib) — "CST Descrição".</summary>
    Task<IReadOnlyList<ItemLookup>> SituacoesTributariasAsync(CancellationToken ct = default);

    /// <summary>Rotinas/módulos do sistema (_cad_rotinas) — usado pelos cadastros multi-rotina.</summary>
    Task<IReadOnlyList<ItemLookup>> RotinasAsync(CancellationToken ct = default);

    /// <summary>Status da rotina Usuário (cad_status, idRotina 48): Ativo/Inativo/Férias/…</summary>
    Task<IReadOnlyList<ItemLookup>> StatusUsuarioAsync(CancellationToken ct = default);

    /// <summary>Categorias da rotina Usuário (cad_categorias, idRoot 48): Padrão/Avançado.</summary>
    Task<IReadOnlyList<ItemLookup>> CategoriasUsuarioAsync(CancellationToken ct = default);

    /// <summary>Busca de correntista (cad_correntistas por RazaoSocial) — vínculo do usuário.</summary>
    Task<IReadOnlyList<ItemLookup>> BuscarCorrentistasAsync(string? termo, int limite = 200, CancellationToken ct = default);

    // --- Lookups do cadastro de Correntista ---
    Task<IReadOnlyList<ItemLookup>> NaturezasJuridicasAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ItemLookup>> UfsAsync(CancellationToken ct = default);
    /// <summary>Municípios de uma UF (tab_municipio, 5564 linhas — sempre filtrado por UF).</summary>
    Task<IReadOnlyList<ItemLookup>> MunicipiosAsync(int idUf, CancellationToken ct = default);
    Task<IReadOnlyList<ItemLookup>> PaisesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ItemLookup>> MeiosContatoAsync(CancellationToken ct = default);
    /// <summary>Status da rotina Correntista (cad_status, idRotina 98).</summary>
    Task<IReadOnlyList<ItemLookup>> StatusCorrentistaAsync(CancellationToken ct = default);
    /// <summary>Categorias da rotina Correntista (cad_categorias, idRoot 98: Pessoa Física/Jurídica/…).</summary>
    Task<IReadOnlyList<ItemLookup>> CategoriasCorrentistaAsync(CancellationToken ct = default);

    // --- Lookups dos papéis Cliente/Fornecedor ---
    Task<IReadOnlyList<ItemLookup>> FormasPagamentoAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ItemLookup>> FormulasPagamentoAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ItemLookup>> TabelasPrecoAsync(CancellationToken ct = default);
    /// <summary>Vendedores (cad_vendedores ⋈ cad_correntistas) — id = idVendedor, descrição = razão social.</summary>
    Task<IReadOnlyList<ItemLookup>> VendedoresAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ItemLookup>> CompradoresAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ItemLookup>> TransportadoresAsync(CancellationToken ct = default);

    /// <summary>Tabelas de comissão (cad_comissoes) — vendedor/comprador.</summary>
    Task<IReadOnlyList<ItemLookup>> ComissoesAsync(CancellationToken ct = default);
    /// <summary>Funcionários (cad_funcionarios) por RazaoSocial — vínculo do comprador.</summary>
    Task<IReadOnlyList<ItemLookup>> FuncionariosAsync(CancellationToken ct = default);
    /// <summary>Categorias de qualquer rotina (cad_categorias por idRoot) — genérico p/ os papéis.</summary>
    Task<IReadOnlyList<ItemLookup>> CategoriasPorRotinaAsync(int idRotina, CancellationToken ct = default);

    /// <summary>Naturezas de operação ativas (cad_naturezas) — "CFOP Natureza". Pedido/Nota.</summary>
    Task<IReadOnlyList<ItemLookup>> NaturezasAsync(CancellationToken ct = default);

    /// <summary>
    /// Busca de fornecedor (cad_fornecedores ⋈ cad_correntistas por RazaoSocial).
    /// Esta é a dependência de correntistas do cadastro de produto.
    /// </summary>
    Task<IReadOnlyList<ItemLookup>> BuscarFornecedoresAsync(string? termo, int limite = 20, CancellationToken ct = default);

    /// <summary>
    /// Busca de produto (cad_produtos por CÓDIGO/DESCRIÇÃO) — id = idProduto, descrição = "CÓDIGO - DescrEstoque".
    /// Usado pelos itens da Composição (BOM) e demais autocompletes de produção. Não filtra por MateriaPrima
    /// (o legado não restringe a composição pela flag).
    /// </summary>
    Task<IReadOnlyList<ItemLookup>> BuscarProdutosAsync(string? termo, int limite = 50, CancellationToken ct = default);

    /// <summary>Bancos (tab_bancos) — "Código - Nome". Controle de cheques.</summary>
    Task<IReadOnlyList<ItemLookup>> BancosAsync(CancellationToken ct = default);
    /// <summary>Status de uma rotina qualquer (cad_status por idRotina) — genérico (ex.: cheque 75).</summary>
    Task<IReadOnlyList<ItemLookup>> StatusPorRotinaAsync(int idRotina, CancellationToken ct = default);

    /// <summary>Transações contábeis (cad_transcontabil) — "Código - Descrição". Combos da baixa de contas.</summary>
    Task<IReadOnlyList<ItemLookup>> TransacoesContabeisAsync(CancellationToken ct = default);
    /// <summary>Plano de contas (cad_contas) — "Código - Descrição". Opcionalmente filtra apenas analíticas (idNatureza = 2).</summary>
    Task<IReadOnlyList<ItemLookup>> ContasContabeisAsync(bool somenteAnaliticas = false, CancellationToken ct = default);
    /// <summary>Grupos referenciais do plano de contas (cad_contasreferencial) — "Código - Descrição".</summary>
    Task<IReadOnlyList<ItemLookup>> ContasReferenciaisAsync(CancellationToken ct = default);
    /// <summary>Categorias de endereço (Faturamento/Entrega/Cobrança — filhos de ENDEREÇOS idPai 30).</summary>
    Task<IReadOnlyList<ItemLookup>> CategoriasEnderecoAsync(CancellationToken ct = default);
    /// <summary>Busca CNAE (tab_cnae) por código/descrição — "Código - Descrição".</summary>
    Task<IReadOnlyList<ItemLookup>> BuscarCnaeAsync(string? termo, int limite = 50, CancellationToken ct = default);
}
