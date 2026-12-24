using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Correntistas;

/// <summary>
/// Linha da lista de correntistas (identidade unificada do SGe). Init-props (não posicional):
/// o Dapper coage smallint/tinyint/bool-expr e o record posicional quebra na materialização.
/// </summary>
public sealed record CorrentistaListItem
{
    public int Id { get; init; }
    public string Codigo { get; init; } = "";
    public string RazaoSocial { get; init; } = "";
    public string NomeFantasia { get; init; } = "";
    public string Local { get; init; } = "";
    public string CnpjCpf { get; init; } = "";
    public string StatusDescricao { get; init; } = "";
    public bool Ativo { get; init; }
}

/// <summary>Endereço de um correntista (cad_enderecos, 1:N). idCategoria = tipo do endereço
/// (519 Faturamento / 520 Entrega / 521 Cobrança — filhos da categoria ENDEREÇOS idPai 30).</summary>
public sealed record Endereco
{
    public int Id { get; init; }
    public int IdCategoria { get; init; }
    public int IdUf { get; init; }
    public int IdMunicipio { get; init; }
    public int IdPais { get; init; }
    public string Cep { get; init; } = "";
    public string Logradouro { get; init; } = "";
    public string Numero { get; init; } = "";
    public string Complemento { get; init; } = "";
    public string Bairro { get; init; } = "";
    public string Observacao { get; init; } = "";
}

/// <summary>CNAE vinculado ao correntista (cad_cnae M:N → tab_cnae). Id = tab_cnae.idCNAE.</summary>
public sealed record Cnae
{
    public int Id { get; init; }
    public string Codigo { get; init; } = "";
    public string Descricao { get; init; } = "";
}

/// <summary>Contato de um correntista (cad_contatos, 1:N).</summary>
public sealed record Contato
{
    public int Id { get; init; }
    public int IdMeiosContato { get; init; }
    public string Nome { get; init; } = "";
    public string Cargo { get; init; } = "";
    public string MeioContato { get; init; } = "";
    public string CnpjCpf { get; init; } = "";
    public string Observacao { get; init; } = "";
}

/// <summary>
/// Papel Cliente do correntista (cad_clientes, 1:1). Campos editáveis + históricos (read-only,
/// preenchidos pelo movimento — nunca gravados pela ficha).
/// </summary>
public sealed record PapelCliente
{
    public int IdVendedor { get; init; }
    public int IdTransportador { get; init; }
    public int IdFormaPagto { get; init; }
    public int IdFormulaPagto { get; init; }
    public int IdTabPreco { get; init; }
    public string PrazoPagto { get; init; } = "";
    public string Referencias { get; init; } = "";
    public decimal LimiteCredito { get; init; }
    public decimal Desconto { get; init; }
    public string CodSuframa { get; init; } = "";
    public string RoteiroEntrega { get; init; } = "";
    // Históricos (read-only)
    public long DataUltVenda { get; init; }
    public decimal ValorUltVenda { get; init; }
    public decimal FatAnual { get; init; }
    public decimal BalTresUltAno { get; init; }
}

/// <summary>Papel Fornecedor do correntista (cad_fornecedores, 1:1). Editáveis + históricos read-only.</summary>
public sealed record PapelFornecedor
{
    public int IdComprador { get; init; }
    public int IdTransportador { get; init; }
    public int IdFormaPagto { get; init; }
    public int IdFormulaPagto { get; init; }
    public int IdTabPreco { get; init; }
    public string PrazoPagto { get; init; } = "";
    public string Referencias { get; init; } = "";
    public decimal LimiteCredito { get; init; }
    public decimal Desconto { get; init; }
    // Históricos (read-only)
    public long DataUltCompra { get; init; }
    public decimal ValorUltCompra { get; init; }
    public decimal FatAnual { get; init; }
    public decimal BalTresUltAno { get; init; }
}

/// <summary>Papel Vendedor (cad_vendedores, 1:1). Editáveis + históricos read-only.</summary>
public sealed record PapelVendedor
{
    public string Codigo { get; init; } = "";
    public int IdCategoria { get; init; }
    public int IdComissao { get; init; }
    public decimal Comissao { get; init; }
    public decimal LimiteCredito { get; init; }
    public string Observacao { get; init; } = "";
    public long DataUltVenda { get; init; }
    public decimal ValorUltVenda { get; init; }
}

/// <summary>Papel Comprador (cad_compradores, 1:1). Editáveis + históricos read-only.</summary>
public sealed record PapelComprador
{
    public string Codigo { get; init; } = "";
    public int IdCategoria { get; init; }
    public int IdFuncionario { get; init; }
    public string Regiao { get; init; } = "";
    public int IdComissao { get; init; }
    public decimal Comissao { get; init; }
    public decimal LimiteCredito { get; init; }
    public string Observacao { get; init; } = "";
    public long DataUltVenda { get; init; }
    public decimal ValorUltVenda { get; init; }
}

/// <summary>Papel Transportador (cad_transportadores, 1:1) — mínimo.</summary>
public sealed record PapelTransportador
{
    public int IdCategoria { get; init; }
    public string Observacao { get; init; } = "";
}

/// <summary>Papel Meeiro (cad_meeiros, 1:1) — fornecedor de matéria-prima dos lotes. Mínimo.</summary>
public sealed record PapelMeeiro
{
    public int IdCategoria { get; init; }
    public string Observacao { get; init; } = "";
}

/// <summary>
/// Papel Funcionário (cad_funcionarios, 1:1). Entidade própria com endereço inline (não usa
/// cad_enderecos) e identidade própria (RazaoSocial/CPF/RG). Municipio é texto livre, não idMunicipio.
/// </summary>
public sealed record PapelFuncionario
{
    public int IdCategoria { get; init; }
    public int IdUf { get; init; }
    public string Codigo { get; init; } = "";
    public string NomeFantasia { get; init; } = "";
    public string RazaoSocial { get; init; } = "";
    public string Cpf { get; init; } = "";
    public string Rg { get; init; } = "";
    public string Cep { get; init; } = "";
    public string Logradouro { get; init; } = "";
    public string Numero { get; init; } = "";
    public string Complemento { get; init; } = "";
    public string Bairro { get; init; } = "";
    public string Municipio { get; init; } = "";
    public string Observacao { get; init; } = "";
    public string Referencias { get; init; } = "";
}

/// <summary>Detalhe do correntista (mestre + filhos 1:N) para a ficha unificada.</summary>
public sealed record CorrentistaDetalhe
{
    public int Id { get; init; }
    public string Codigo { get; init; } = "";
    public string RazaoSocial { get; init; } = "";
    public string NomeFantasia { get; init; } = "";
    public string Local { get; init; } = "";
    public string CnpjCpf { get; init; } = "";
    public string IeRg { get; init; } = "";
    public int IdStatus { get; init; }
    public int IdCategoria { get; init; }
    public int IdNatJuridica { get; init; }
    public string Observacao { get; init; } = "";
    public string CodigoBarra { get; init; } = "";
    public string EanEntrega { get; init; } = "";
    public string EanCobranca { get; init; } = "";
    public IReadOnlyList<Endereco> Enderecos { get; init; } = [];
    public IReadOnlyList<Contato> Contatos { get; init; } = [];
    public IReadOnlyList<Cnae> Cnaes { get; init; } = [];
    /// <summary>Papel Cliente (null = o correntista não é cliente).</summary>
    public PapelCliente? Cliente { get; init; }
    /// <summary>Papel Fornecedor (null = não é fornecedor).</summary>
    public PapelFornecedor? Fornecedor { get; init; }
    public PapelVendedor? Vendedor { get; init; }
    public PapelComprador? Comprador { get; init; }
    public PapelTransportador? Transportador { get; init; }
    public PapelFuncionario? Funcionario { get; init; }
    public PapelMeeiro? Meeiro { get; init; }
}

/// <summary>Dados de gravação do correntista (mestre + filhos a regravar via DELETE+reinsert).</summary>
public sealed record CorrentistaGravacao
{
    public string Codigo { get; init; } = "";
    public string RazaoSocial { get; init; } = "";
    public string NomeFantasia { get; init; } = "";
    public string Local { get; init; } = "";
    public string CnpjCpf { get; init; } = "";
    public string IeRg { get; init; } = "";
    public int IdStatus { get; init; }
    public int IdCategoria { get; init; }
    public int IdNatJuridica { get; init; }
    public string Observacao { get; init; } = "";
    public string CodigoBarra { get; init; } = "";
    public string EanEntrega { get; init; } = "";
    public string EanCobranca { get; init; } = "";
    public IReadOnlyList<Endereco> Enderecos { get; init; } = [];
    public IReadOnlyList<Contato> Contatos { get; init; } = [];
    /// <summary>CNAEs do correntista (ids de tab_cnae) — regravados via DELETE+reinsert em cad_cnae.</summary>
    public IReadOnlyList<int> Cnaes { get; init; } = [];
    /// <summary>Papel Cliente a gravar (null = remover/não criar a linha em cad_clientes).</summary>
    public PapelCliente? Cliente { get; init; }
    /// <summary>Papel Fornecedor a gravar (null = remover/não criar a linha em cad_fornecedores).</summary>
    public PapelFornecedor? Fornecedor { get; init; }
    public PapelVendedor? Vendedor { get; init; }
    public PapelComprador? Comprador { get; init; }
    public PapelTransportador? Transportador { get; init; }
    public PapelFuncionario? Funcionario { get; init; }
    public PapelMeeiro? Meeiro { get; init; }

    /// <summary>Status da rotina Correntista (98): 121 = Ativo, 122 = Inativo (soft-delete).</summary>
    public const int StatusAtivo = 121;
    public const int StatusInativo = 122;
    /// <summary>Status ativo dos papéis por rotina: Cliente(11)=1, Fornecedor(13)=37,
    /// Vendedor(34)=89, Comprador(54)=20, Transportador(114)=197, Funcionário(5)=43.</summary>
    public const int StatusClienteAtivo = 1;
    public const int StatusFornecedorAtivo = 37;
    public const int StatusVendedorAtivo = 89;
    public const int StatusCompradorAtivo = 20;
    public const int StatusTransportadorAtivo = 197;
    public const int StatusFuncionarioAtivo = 43;
    /// <summary>Meeiro (rotina 120) reusa o status Ativo do mestre (121).</summary>
    public const int StatusMeeiroAtivo = 121;
}

/// <summary>Critérios da lista de correntistas (busca + sort + paginação).</summary>
public sealed record CorrentistaFiltro(
    string? Termo = null,
    string OrdenarPor = "razaoSocial",
    bool Descendente = false,
    int Pagina = 1,
    int Tamanho = 50);

public interface ICorrentistaRepository
{
    Task<PagedResult<CorrentistaListItem>> ListarAsync(CorrentistaFiltro filtro, CancellationToken ct = default);
    Task<CorrentistaDetalhe?> ObterAsync(int id, CancellationToken ct = default);
    Task<int> CriarAsync(CorrentistaGravacao correntista, CancellationToken ct = default);
    Task<bool> AtualizarAsync(int id, CorrentistaGravacao correntista, CancellationToken ct = default);
    /// <summary>Inativa (soft-delete): idStatus = 122. False se o id não existe.</summary>
    Task<bool> InativarAsync(int id, CancellationToken ct = default);
    /// <summary>True se já existe outro correntista com esse Código (idExcluir ignora o próprio).</summary>
    Task<bool> CodigoExisteAsync(string codigo, int? idExcluir = null, CancellationToken ct = default);
}
