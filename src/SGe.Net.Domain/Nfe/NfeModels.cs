namespace SGe.Net.Domain.Nfe;

/// <summary>Status (cad_status, rotina 22) do ciclo NF-e.</summary>
public static class StatusNfe
{
    public const int Ativa = 53;          // nota gerada, ainda não transmitida
    public const int ConfirmadoFornecedor = 200; // NF de entrada de fornecedor (legado NF_FORNECEDOR_STATUS_CONFIRMADO)
    public const int Cancelada = 55;
    public const int Transmitida = 188;
    public const int Rejeitada = 209;
    public const int Autorizada = 211;
    public const int Inutilizada = 217;
}

/// <summary>Item da nota com os campos fiscais necessários para o XML da NF-e.</summary>
public sealed record NotaNfeItem
{
    public int Numero { get; init; }       // nItem (1..n)
    public string Codigo { get; init; } = "";
    public string Descricao { get; init; } = "";
    public string Ncm { get; init; } = "";
    public string Cfop { get; init; } = "";
    public string Unidade { get; init; } = "";
    public decimal Quantidade { get; init; }
    public decimal PrecoUnitario { get; init; }
    public decimal TotalProduto { get; init; }
    public string Csosn { get; init; } = "";
    public string Cst { get; init; } = "";
    public decimal IcmsBase { get; init; }
    public decimal IcmsAliquota { get; init; }
    public decimal IcmsValor { get; init; }
    public decimal IpiValor { get; init; }
    public decimal PisBase { get; init; }
    public decimal PisAliquota { get; init; }
    public decimal PisValor { get; init; }
    public decimal CofinsBase { get; init; }
    public decimal CofinsAliquota { get; init; }
    public decimal CofinsValor { get; init; }
}

/// <summary>Nota fiscal pronta para virar NF-e: cabeçalho + destinatário + itens + totais.</summary>
public sealed record NotaNfe
{
    public int Id { get; init; }
    public int IdEmpresa { get; init; }
    public int IdPedido { get; init; }
    public int Numero { get; init; }       // idNFe
    public string Serie { get; init; } = "1";
    public string Modelo { get; init; } = "55";
    public long DataEmissao { get; init; } // epoch (segundos)
    public int IdStatus { get; init; }
    public string Cfop { get; init; } = "";
    public string NaturezaOp { get; init; } = "";
    public string ChaveAcesso { get; init; } = "";
    public string Protocolo { get; init; } = "";

    // Destinatário (snapshot do cliente na nota)
    public string DestNome { get; init; } = "";
    public string DestCnpjCpf { get; init; } = "";
    public string DestIe { get; init; } = "";
    public string DestLogradouro { get; init; } = "";
    public string DestNumero { get; init; } = "";
    public string DestBairro { get; init; } = "";
    public int DestCodMunicipio { get; init; }
    public string DestMunicipio { get; init; } = "";
    public string DestUf { get; init; } = "";
    public string DestCep { get; init; } = "";
    public string DestTelefone { get; init; } = "";

    // Totais
    public decimal TotalProduto { get; init; }
    public decimal TotalNota { get; init; }
    public decimal IcmsBase { get; init; }
    public decimal IcmsValor { get; init; }
    public decimal IcmsValorSt { get; init; }
    public decimal IpiValor { get; init; }
    public decimal Pis { get; init; }
    public decimal Cofins { get; init; }
    public decimal Frete { get; init; }
    public decimal Seguro { get; init; }
    public decimal Desconto { get; init; }
    public decimal Despesas { get; init; }

    public IReadOnlyList<NotaNfeItem> Itens { get; init; } = [];
}

/// <summary>Resultado da transmissão (real ou stub).</summary>
public sealed record ResultadoTransmissaoNfe(
    bool Autorizada, int CStat, string Motivo, string Protocolo, string Recibo, string Xml);

public interface INfeRepository
{
    /// <summary>Carrega a nota com os campos fiscais p/ o XML. Null se não existe.</summary>
    Task<NotaNfe?> ObterParaNfeAsync(int idNota, CancellationToken ct = default);

    /// <summary>Grava a autorização: idNFe, chave, recibo, status Autorizada + linha no histórico.</summary>
    Task DefinirAutorizadaAsync(int idNota, int numero, string chave, string protocolo, string recibo,
        int cStat, CancellationToken ct = default);

    /// <summary>Registra o evento de cancelamento da NF-e no histórico (status já tratado no estorno).</summary>
    Task RegistrarEventoCancelamentoAsync(int idNota, string justificativa, string protocolo,
        CancellationToken ct = default);
}
