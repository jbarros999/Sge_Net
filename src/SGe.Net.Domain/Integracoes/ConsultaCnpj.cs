namespace SGe.Net.Domain.Integracoes;

/// <summary>
/// Dados públicos de um CNPJ (cadastro da Receita Federal), normalizados para prefill de cadastros
/// (Empresa/Emitente agora; reusável para Correntista/Cliente/Fornecedor, que têm endereço).
/// ⚠️ Não traz Inscrição Estadual — isso só via SEFAZ/Sintegra (CCC), que exige certificado A1 e é por UF.
/// </summary>
public sealed record DadosCnpj
{
    public string Cnpj { get; init; } = "";
    public string RazaoSocial { get; init; } = "";
    public string NomeFantasia { get; init; } = "";
    public string SituacaoCadastral { get; init; } = "";
    public string Logradouro { get; init; } = "";
    public string Numero { get; init; } = "";
    public string Complemento { get; init; } = "";
    public string Bairro { get; init; } = "";
    public string Municipio { get; init; } = "";
    public string Uf { get; init; } = "";
    public string Cep { get; init; } = "";
    public string Telefone { get; init; } = "";
    public string Email { get; init; } = "";
    public string CnaeCodigo { get; init; } = "";
    public string CnaeDescricao { get; init; } = "";
    public string NaturezaJuridicaCodigo { get; init; } = "";
    public string NaturezaJuridica { get; init; } = "";
    public string Porte { get; init; } = "";
}

/// <summary>Porta de consulta de CNPJ em base pública (Receita Federal). Implementada na Infrastructure.</summary>
public interface IConsultaCnpjService
{
    /// <summary>Consulta o CNPJ (14 dígitos, com ou sem máscara). Retorna null se não encontrado.</summary>
    /// <exception cref="ArgumentException">CNPJ com formato inválido.</exception>
    Task<DadosCnpj?> ConsultarAsync(string cnpj, CancellationToken ct = default);
}
