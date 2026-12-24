using SGe.Net.Domain.Common;

namespace SGe.Net.Domain.Empresas;

/// <summary>Linha da lista de empresas/emitentes (cad_empresas). Init-props.</summary>
public sealed record EmpresaListItem
{
    public int Id { get; init; }
    public string Codigo { get; init; } = "";
    public string RazaoSocial { get; init; } = "";
    public string NomeFantasia { get; init; } = "";
    public string CnpjCpf { get; init; } = "";
    public int Crt { get; init; }
    public string StatusDescricao { get; init; } = "";
}

public sealed record EmpresaLoginOpcao
{
    public int Id { get; init; }
    public string RazaoSocial { get; init; } = "";
}

/// <summary>Detalhe/gravação da empresa (subconjunto editável de cad_empresas — identidade + fiscal + SMTP).</summary>
public sealed record EmpresaDetalhe
{
    public int Id { get; init; }
    public string Codigo { get; init; } = "";
    public string RazaoSocial { get; init; } = "";
    public string NomeFantasia { get; init; } = "";
    public string Local { get; init; } = "";
    public string CnpjCpf { get; init; } = "";
    public string IeRg { get; init; } = "";
    public string Im { get; init; } = "";
    public int IdNatJuridica { get; init; }
    public int Crt { get; init; }
    public string Csosn { get; init; } = "";
    public decimal AliqPermSn { get; init; }
    public decimal CreditoIcms { get; init; }
    public decimal AliqMatPrima { get; init; }
    public decimal AliqPisEnt { get; init; }
    public decimal AliqPisSai { get; init; }
    public decimal AliqCofinsEnt { get; init; }
    public decimal AliqCofinsSai { get; init; }
    public string EmailSmtp { get; init; } = "";
    public string ServidorSmtp { get; init; } = "";
    public string PortaSmtp { get; init; } = "";
    public bool SslSmtp { get; init; }
    public string SenhaSmtp { get; init; } = "";
    public bool TransContabil { get; init; }
    public string Observacoes { get; init; } = "";
    public long UltimaNota { get; init; }
}

public sealed record EmpresaFiltro(
    string? Termo = null, string OrdenarPor = "razaoSocial", bool Descendente = false, int Pagina = 1, int Tamanho = 50);
