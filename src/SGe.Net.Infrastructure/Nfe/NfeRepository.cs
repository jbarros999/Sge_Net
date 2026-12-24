using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Nfe;

namespace SGe.Net.Infrastructure.Nfe;

/// <summary>
/// Persistência específica da NF-e: leitura da nota para o XML e gravação do retorno (autorização /
/// evento de cancelamento) em arq_notasfiscais + arq_notasfiscaishistorico.
/// </summary>
public sealed class NfeRepository(string connectionString) : INfeRepository
{
    public async Task<NotaNfe?> ObterParaNfeAsync(int idNota, CancellationToken ct = default)
    {
        const string sql = """
            SELECT nf.idNotaFiscal AS Id, nf.idEmpresa AS IdEmpresa, nf.idPedido AS IdPedido, nf.idNFe AS Numero,
                   COALESCE(NULLIF(nf.Serie,''),'1') AS Serie, COALESCE(NULLIF(nf.Modelo,''),'55') AS Modelo,
                   COALESCE(UNIX_TIMESTAMP(CASE WHEN nf.DataEmissao LIKE '____-__-__%' THEN nf.DataEmissao END),0) AS DataEmissao,
                   nf.idStatus AS IdStatus, COALESCE(nf.CFOP1,'') AS Cfop, COALESCE(nf.Natureza,'VENDA') AS NaturezaOp,
                   COALESCE(nf.idChaveNFe,'') AS ChaveAcesso,
                   COALESCE((SELECT h.Protocolo FROM arq_notasfiscaishistorico h
                             WHERE h.idNotaFiscal = nf.idNotaFiscal AND h.Codigo = 100
                             ORDER BY h.idRetorno DESC LIMIT 1), '') AS Protocolo,
                   COALESCE(NULLIF(nf.ClienteNome,''), cor.RazaoSocial, cor.NomeFantasia, '') AS DestNome,
                   COALESCE(NULLIF(nf.ClienteCNPJ_CPF,''), cor.CNPJ_CPF, '') AS DestCnpjCpf,
                   COALESCE(NULLIF(nf.ClienteIE_RG,''), cor.IE_RG, '') AS DestIe,
                   COALESCE(nf.ClienteLogradouro,'') AS DestLogradouro, COALESCE(nf.ClienteNumero,'') AS DestNumero,
                   COALESCE(nf.ClienteBairro,'') AS DestBairro, COALESCE(nf.ClienteidMunicipio,0) AS DestCodMunicipio,
                   COALESCE(nf.ClienteMunicipio,'') AS DestMunicipio, COALESCE(nf.ClienteUF,'') AS DestUf,
                   COALESCE(nf.ClienteCEP,'') AS DestCep, COALESCE(nf.ClienteTelefone,'') AS DestTelefone,
                   CAST(nf.TotalProduto AS DECIMAL(14,2)) AS TotalProduto, CAST(nf.TotalNota AS DECIMAL(14,2)) AS TotalNota,
                   CAST(nf.ICMSBaseCalc AS DECIMAL(14,2)) AS IcmsBase, CAST(nf.ICMSValor AS DECIMAL(14,2)) AS IcmsValor,
                   CAST(nf.ICMSValorSubst AS DECIMAL(14,2)) AS IcmsValorSt, CAST(COALESCE(nf.IPIValor,0) AS DECIMAL(14,2)) AS IpiValor,
                   CAST(COALESCE(nf.PIS,0) AS DECIMAL(14,2)) AS Pis, CAST(COALESCE(nf.COFINS,0) AS DECIMAL(14,2)) AS Cofins,
                   CAST(nf.Frete AS DECIMAL(14,2)) AS Frete, CAST(nf.Seguro AS DECIMAL(14,2)) AS Seguro,
                   CAST(nf.Desconto AS DECIMAL(14,2)) AS Desconto, CAST(nf.Despesas AS DECIMAL(14,2)) AS Despesas
            FROM arq_notasfiscais nf
            LEFT JOIN cad_correntistas cor ON cor.idCorrentista = nf.idCorrentista
            WHERE nf.idNotaFiscal = @idNota;

            SELECT COALESCE(Codigo,'') AS Codigo, COALESCE(DescrProduto,'') AS Descricao, COALESCE(CodigoNCM,'') AS Ncm,
                   COALESCE(CFOP,'') AS Cfop, COALESCE(Unidade,'') AS Unidade, CAST(Quantidade AS DECIMAL(14,4)) AS Quantidade,
                   CAST(PrecoUnitario AS DECIMAL(14,4)) AS PrecoUnitario, CAST(TotalProduto AS DECIMAL(14,2)) AS TotalProduto,
                   COALESCE(CSOSN,'') AS Csosn, COALESCE(SitTrib,'') AS Cst,
                   CAST(ICMSBaseCalc AS DECIMAL(14,2)) AS IcmsBase, CAST(ICMSAliquota AS DECIMAL(14,2)) AS IcmsAliquota,
                   CAST(ICMSValor AS DECIMAL(14,2)) AS IcmsValor, CAST(COALESCE(IPIValor,0) AS DECIMAL(14,2)) AS IpiValor,
                   CAST(COALESCE(PISBasecalc,0) AS DECIMAL(14,2)) AS PisBase, CAST(COALESCE(PISAliquota,0) AS DECIMAL(14,2)) AS PisAliquota,
                   CAST(COALESCE(PISValor,0) AS DECIMAL(14,2)) AS PisValor, CAST(COALESCE(COFINSBasecalc,0) AS DECIMAL(14,2)) AS CofinsBase,
                   CAST(COALESCE(COFINSAliquota,0) AS DECIMAL(14,2)) AS CofinsAliquota, CAST(COALESCE(COFINSValor,0) AS DECIMAL(14,2)) AS CofinsValor
            FROM arq_notasfiscaisitens WHERE idNotaFiscal = @idNota ORDER BY idNotaFiscalItem;
            """;
        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, new { idNota }, cancellationToken: ct));
        NotaNfe? header = await multi.ReadSingleOrDefaultAsync<NotaNfe>();
        if (header is null) return null;
        var brutos = (await multi.ReadAsync<NotaNfeItem>()).AsList();
        var itens = brutos.Select((it, i) => it with { Numero = i + 1 }).ToList();
        return header with { Itens = itens };
    }

    public async Task DefinirAutorizadaAsync(int idNota, int numero, string chave, string protocolo, string recibo,
        int cStat, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        await cnn.ExecuteAsync(new CommandDefinition("""
            UPDATE arq_notasfiscais
               SET idNFe = @numero, idChaveNFe = @chave, idRecAutorizacao = @recibo, idStatus = @status
             WHERE idNotaFiscal = @idNota
            """, new { idNota, numero, chave, recibo = Trunc(recibo, 15), status = StatusNfe.Autorizada }, tx, cancellationToken: ct));

        await cnn.ExecuteAsync(new CommandDefinition("""
            INSERT INTO arq_notasfiscaishistorico (idNotaFiscal, Protocolo, Origem, NumeroNFe, Observacao, Emissao, NroLote, Codigo)
            VALUES (@idNota, @protocolo, 'SGe.Net (homologação/stub)', @chave, 'Autorizado o uso da NF-e', @emissao, 0, @cStat)
            """, new
        {
            idNota,
            protocolo = Trunc(protocolo, 47),
            chave = Trunc(chave, 44),
            emissao = DateTimeOffset.Now.ToUnixTimeSeconds(),
            cStat
        }, tx, cancellationToken: ct));

        await tx.CommitAsync(ct);
    }

    public async Task RegistrarEventoCancelamentoAsync(int idNota, string justificativa, string protocolo,
        CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        string? chave = await cnn.ExecuteScalarAsync<string?>(new CommandDefinition(
            "SELECT idChaveNFe FROM arq_notasfiscais WHERE idNotaFiscal = @idNota", new { idNota }, cancellationToken: ct));

        await cnn.ExecuteAsync(new CommandDefinition("""
            INSERT INTO arq_notasfiscaishistorico (idNotaFiscal, Protocolo, Origem, NumeroNFe, Observacao, Emissao, NroLote, Codigo)
            VALUES (@idNota, @protocolo, 'Cancelamento NF-e (homologação/stub)', @chave, @justificativa, @emissao, 0, 135)
            """, new
        {
            idNota,
            protocolo = Trunc(protocolo, 47),
            chave = Trunc(chave ?? "", 44),
            justificativa,
            emissao = DateTimeOffset.Now.ToUnixTimeSeconds()
        }, cancellationToken: ct));
    }

    private static string Trunc(string s, int max) => string.IsNullOrEmpty(s) ? "" : (s.Length <= max ? s : s[..max]);
}
