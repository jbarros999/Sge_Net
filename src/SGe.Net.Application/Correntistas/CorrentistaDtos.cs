namespace SGe.Net.Application.Correntistas;

public sealed record CorrentistaListItemDto(
    int Id, string Codigo, string RazaoSocial, string NomeFantasia, string Local, string CnpjCpf, string StatusDescricao, bool Ativo);

public sealed record EnderecoDto(
    int Id, int IdCategoria, int IdUf, int IdMunicipio, int IdPais,
    string Cep, string Logradouro, string Numero, string Complemento, string Bairro, string Observacao);

public sealed record CnaeDto(int Id, string Codigo, string Descricao);

public sealed record ContatoDto(
    int Id, int IdMeiosContato, string Nome, string Cargo, string MeioContato, string CnpjCpf, string Observacao);

/// <summary>Papel Cliente (editáveis + históricos read-only).</summary>
public sealed record PapelClienteDto(
    int IdVendedor, int IdTransportador, int IdFormaPagto, int IdFormulaPagto, int IdTabPreco,
    string PrazoPagto, string Referencias, decimal LimiteCredito, decimal Desconto, string CodSuframa,
    string RoteiroEntrega, long DataUltVenda, decimal ValorUltVenda, decimal FatAnual, decimal BalTresUltAno);

/// <summary>Papel Fornecedor (editáveis + históricos read-only).</summary>
public sealed record PapelFornecedorDto(
    int IdComprador, int IdTransportador, int IdFormaPagto, int IdFormulaPagto, int IdTabPreco,
    string PrazoPagto, string Referencias, decimal LimiteCredito, decimal Desconto,
    long DataUltCompra, decimal ValorUltCompra, decimal FatAnual, decimal BalTresUltAno);

/// <summary>Papel Vendedor (editáveis + históricos read-only).</summary>
public sealed record PapelVendedorDto(
    string Codigo, int IdCategoria, int IdComissao, decimal Comissao, decimal LimiteCredito, string Observacao,
    long DataUltVenda, decimal ValorUltVenda);

/// <summary>Papel Comprador.</summary>
public sealed record PapelCompradorDto(
    string Codigo, int IdCategoria, int IdFuncionario, string Regiao, int IdComissao, decimal Comissao,
    decimal LimiteCredito, string Observacao, long DataUltVenda, decimal ValorUltVenda);

/// <summary>Papel Transportador (mínimo).</summary>
public sealed record PapelTransportadorDto(int IdCategoria, string Observacao);

/// <summary>Papel Meeiro (mínimo — fornecedor de MP).</summary>
public sealed record PapelMeeiroDto(int IdCategoria, string Observacao);

/// <summary>Papel Funcionário (entidade própria, endereço inline).</summary>
public sealed record PapelFuncionarioDto(
    int IdCategoria, int IdUf, string Codigo, string NomeFantasia, string RazaoSocial, string Cpf, string Rg,
    string Cep, string Logradouro, string Numero, string Complemento, string Bairro, string Municipio,
    string Observacao, string Referencias);

/// <summary>Detalhe do correntista (mestre + filhos + papéis) devolvido à ficha.</summary>
public sealed record CorrentistaDetalheDto(
    int Id, string Codigo, string RazaoSocial, string NomeFantasia, string Local, string CnpjCpf, string IeRg,
    int IdStatus, int IdCategoria, int IdNatJuridica, string Observacao, string CodigoBarra, string EanEntrega,
    string EanCobranca, IReadOnlyList<EnderecoDto> Enderecos, IReadOnlyList<ContatoDto> Contatos, IReadOnlyList<CnaeDto> Cnaes,
    PapelClienteDto? Cliente, PapelFornecedorDto? Fornecedor,
    PapelVendedorDto? Vendedor, PapelCompradorDto? Comprador, PapelTransportadorDto? Transportador, PapelFuncionarioDto? Funcionario,
    PapelMeeiroDto? Meeiro);

/// <summary>Entrada de criação/edição (papéis null = remover/não criar).</summary>
public sealed record CorrentistaInputDto(
    string Codigo, string RazaoSocial, string NomeFantasia, string Local, string CnpjCpf, string IeRg,
    int IdStatus, int IdCategoria, int IdNatJuridica, string Observacao, string CodigoBarra, string EanEntrega,
    string EanCobranca, IReadOnlyList<EnderecoDto>? Enderecos, IReadOnlyList<ContatoDto>? Contatos, IReadOnlyList<int>? Cnaes,
    PapelClienteInputDto? Cliente, PapelFornecedorInputDto? Fornecedor,
    PapelVendedorInputDto? Vendedor, PapelCompradorInputDto? Comprador,
    PapelTransportadorInputDto? Transportador, PapelFuncionarioInputDto? Funcionario, PapelMeeiroInputDto? Meeiro);

public sealed record PapelMeeiroInputDto(int IdCategoria, string Observacao);

public sealed record PapelVendedorInputDto(
    string Codigo, int IdCategoria, int IdComissao, decimal Comissao, decimal LimiteCredito, string Observacao);

public sealed record PapelCompradorInputDto(
    string Codigo, int IdCategoria, int IdFuncionario, string Regiao, int IdComissao, decimal Comissao,
    decimal LimiteCredito, string Observacao);

public sealed record PapelTransportadorInputDto(int IdCategoria, string Observacao);

public sealed record PapelFuncionarioInputDto(
    int IdCategoria, int IdUf, string Codigo, string NomeFantasia, string RazaoSocial, string Cpf, string Rg,
    string Cep, string Logradouro, string Numero, string Complemento, string Bairro, string Municipio,
    string Observacao, string Referencias);

/// <summary>Entrada do papel Cliente (só editáveis — históricos não trafegam de volta).</summary>
public sealed record PapelClienteInputDto(
    int IdVendedor, int IdTransportador, int IdFormaPagto, int IdFormulaPagto, int IdTabPreco,
    string PrazoPagto, string Referencias, decimal LimiteCredito, decimal Desconto, string CodSuframa, string RoteiroEntrega);

/// <summary>Entrada do papel Fornecedor (só editáveis).</summary>
public sealed record PapelFornecedorInputDto(
    int IdComprador, int IdTransportador, int IdFormaPagto, int IdFormulaPagto, int IdTabPreco,
    string PrazoPagto, string Referencias, decimal LimiteCredito, decimal Desconto);
