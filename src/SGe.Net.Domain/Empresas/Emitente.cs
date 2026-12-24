namespace SGe.Net.Domain.Empresas;

/// <summary>
/// Emitente da NF-e (empresa). Identidade fiscal vem de cad_empresas; o endereço — que cad_empresas
/// não guarda — é lido do snapshot da última nota da empresa (campos Empresa* de arq_notasfiscais).
/// </summary>
public sealed record Emitente
{
    public int IdEmpresa { get; init; }
    public string Cnpj { get; init; } = "";
    public string Ie { get; init; } = "";
    public string Im { get; init; } = "";
    public string RazaoSocial { get; init; } = "";
    public string Fantasia { get; init; } = "";
    /// <summary>Regime tributário (1 Simples Nacional, 2 SN excesso, 3 Normal).</summary>
    public int Crt { get; init; }
    /// <summary>Último número de NF-e emitido pela empresa (cad_empresas.UltimaNota).</summary>
    public int UltimaNota { get; init; }
    public string Logradouro { get; init; } = "";
    public string Numero { get; init; } = "";
    public string Bairro { get; init; } = "";
    /// <summary>Código IBGE do município (7 díg).</summary>
    public int CodMunicipio { get; init; }
    public string Municipio { get; init; } = "";
    public string Uf { get; init; } = "";
    public string Cep { get; init; } = "";
    public string Telefone { get; init; } = "";
    /// <summary>Código IBGE da UF (2 díg) — usado na chave de acesso. Ex.: SP=35.</summary>
    public int CodUf { get; init; }
}

public interface IEmpresaRepository
{
    Task<IReadOnlyList<EmpresaLoginOpcao>> ListarOpcoesLoginAsync(CancellationToken ct = default);

    /// <summary>Emitente configurado (cad_empresas + endereço do snapshot da última nota). Null se não existe.</summary>
    Task<Emitente?> ObterEmitenteAsync(int idEmpresa, CancellationToken ct = default);

    /// <summary>Incrementa cad_empresas.UltimaNota e retorna o novo número (próxima NF-e da série).</summary>
    Task<int> ProximoNumeroNotaAsync(int idEmpresa, CancellationToken ct = default);

    // --- CRUD da Empresa (cadastro/configuração do emitente, rotina 117) ---
    Task<Common.PagedResult<EmpresaListItem>> ListarAsync(EmpresaFiltro filtro, CancellationToken ct = default);
    Task<EmpresaDetalhe?> ObterAsync(int id, CancellationToken ct = default);
    Task<int> CriarAsync(EmpresaDetalhe empresa, CancellationToken ct = default);
    Task<bool> AtualizarAsync(int id, EmpresaDetalhe empresa, CancellationToken ct = default);
}
