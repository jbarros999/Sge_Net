using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Financeiro;
using SGe.Net.Domain.NotasFiscais;

namespace SGe.Net.Infrastructure.NotasFiscais;

/// <summary>
/// Persistência da Nota Fiscal (arq_notasfiscais + itens) via Dapper. A nota é um snapshot do pedido,
/// gerada no Confirmar (INSERT…SELECT a partir de arq_pedidos/itens). Numeração POR EMPRESA (fiel ao
/// legado CLSLPEDIDO): incrementa cad_empresas.UltimaNota da empresa emitente (do pedido; fallback na
/// empresa configurada) dentro da transação — o lock de linha do InnoDB evita número duplicado. Modelo/Série
/// fixos '55'/'1' (como o legado).
/// </summary>
public sealed class NotaFiscalRepository(string connectionString, ContabilOptions contabil) : INotaFiscalRepository
{
    private static readonly Dictionary<string, string> Ordenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["emissao"] = "nf.DataEmissao",
        ["numero"] = "nf.idNFe",
        ["valor"] = "nf.TotalNota",
        ["status"] = "s.Descricao",
    };
    private static readonly Dictionary<string, string> Filtro = new(StringComparer.OrdinalIgnoreCase)
    {
        ["numero"] = "nf.idNFe",
        ["correntista"] = "COALESCE(NULLIF(cor.RazaoSocial,''), cor.NomeFantasia, nf.ClienteNome, '')",
        ["status"] = "s.Descricao",
        // DataEmissao é string datetime "yyyy-MM-dd HH:mm:ss" no legado (não epoch) → formata direto.
        ["emissao"] = "DATE_FORMAT(nf.DataEmissao,'%d/%m/%Y')",
    };

    // DataEmissao no legado é texto "yyyy-MM-dd HH:mm:ss"; converte p/ epoch (segundos) na leitura.
    // CASE/LIKE garante que só strings datetime válidas vão ao UNIX_TIMESTAMP (default '0'/'' → 0).
    private const string DataEmissaoEpoch =
        "COALESCE(UNIX_TIMESTAMP(CASE WHEN nf.DataEmissao LIKE '____-__-__%' THEN nf.DataEmissao END),0)";

    public async Task<PagedResult<NotaListItem>> ListarAsync(NotaFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        string coluna = Ordenacao.TryGetValue(filtro.OrdenarPor, out var o) ? o : "nf.DataEmissao";
        string direcao = filtro.Descendente ? "DESC" : "ASC";

        var par = new DynamicParameters();
        string where = "WHERE 1=1";
        if (!string.IsNullOrWhiteSpace(filtro.Termo))
        {
            where += " AND (nf.idNFe = @termoNum OR cor.RazaoSocial LIKE @termo OR nf.ClienteNome LIKE @termo)";
            par.Add("termo", $"%{filtro.Termo.Trim()}%");
            par.Add("termoNum", int.TryParse(filtro.Termo.Trim(), out var n) ? n : -1);
        }
        int idx = 0;
        foreach (var (chave, valor) in filtro.Filtros ?? new Dictionary<string, string>())
        {
            if (string.IsNullOrWhiteSpace(valor) || !Filtro.TryGetValue(chave, out var expr)) continue;
            string nome = $"fcol{idx++}";
            where += $" AND {expr} LIKE @{nome}";
            par.Add(nome, $"%{valor.Trim()}%");
        }
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string baseSql = """
            FROM arq_notasfiscais nf
            LEFT JOIN cad_status s ON s.idStatus = nf.idStatus
            LEFT JOIN cad_correntistas cor ON cor.idCorrentista = nf.idCorrentista
            """ + " " + where;
        string sql = $"""
            SELECT COUNT(*) {baseSql};
            SELECT nf.idNotaFiscal AS Id, nf.idNFe AS Numero, nf.idCorrentista AS IdCorrentista,
                   COALESCE(NULLIF(cor.RazaoSocial,''), cor.NomeFantasia, nf.ClienteNome, '') AS CorrentistaNome,
                   {DataEmissaoEpoch} AS DataEmissao, CAST(nf.TotalNota AS DECIMAL(14,3)) AS TotalNota,
                   COALESCE(s.Descricao,'') AS StatusDescricao, (nf.idStatus = 55) AS Cancelada,
                   (nf.idStatus = 211) AS Autorizada
            {baseSql}
            ORDER BY {coluna} {direcao}, nf.idNotaFiscal {direcao}
            LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<NotaListItem>()).AsList();
        return new PagedResult<NotaListItem>(itens, total, pagina, tamanho);
    }

    public async Task<Nota?> ObterAsync(int id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT nf.idNotaFiscal AS Id, nf.idNFe AS Numero, nf.idPedido AS IdPedido, nf.idCorrentista AS IdCorrentista,
                   COALESCE(NULLIF(cor.RazaoSocial,''), cor.NomeFantasia, nf.ClienteNome, '') AS CorrentistaNome,
                   nf.idStatus AS IdStatus, COALESCE(s.Descricao,'') AS StatusDescricao,
                   COALESCE(UNIX_TIMESTAMP(CASE WHEN nf.DataEmissao LIKE '____-__-__%' THEN nf.DataEmissao END),0) AS DataEmissao,
                   COALESCE(nf.CFOP1,'') AS Cfop, COALESCE(nf.Natureza,'') AS Natureza, COALESCE(nf.Modelo,'') AS Modelo,
                   COALESCE(nf.Serie,'') AS Serie, COALESCE(nf.ClienteNome,'') AS ClienteNome, COALESCE(nf.ClienteCNPJ_CPF,'') AS ClienteCnpjCpf,
                   CAST(nf.TotalProduto AS DECIMAL(14,3)) AS TotalProduto, CAST(nf.TotalNota AS DECIMAL(14,3)) AS TotalNota,
                   CAST(nf.ICMSBaseCalc AS DECIMAL(14,3)) AS IcmsBase, CAST(nf.ICMSValor AS DECIMAL(14,3)) AS IcmsValor,
                   CAST(nf.ICMSBaseCalcSubst AS DECIMAL(14,3)) AS IcmsBaseSt, CAST(nf.ICMSValorSubst AS DECIMAL(14,3)) AS IcmsValorSt,
                   CAST(nf.ICMSIsento AS DECIMAL(14,3)) AS IcmsIsento, CAST(nf.ICMSOutros AS DECIMAL(14,3)) AS IcmsOutros,
                   CAST(nf.IPIValor AS DECIMAL(14,3)) AS IpiValor, CAST(nf.PIS AS DECIMAL(14,2)) AS Pis, CAST(nf.COFINS AS DECIMAL(14,2)) AS Cofins,
                   (nf.idStatus = 55) AS Cancelada, (nf.idStatus = 211) AS Autorizada,
                   COALESCE(nf.idChaveNFe,'') AS ChaveAcesso,
                   COALESCE((SELECT h.Protocolo FROM arq_notasfiscaishistorico h
                             WHERE h.idNotaFiscal = nf.idNotaFiscal AND h.Codigo = 100
                             ORDER BY h.idRetorno DESC LIMIT 1), '') AS Protocolo
            FROM arq_notasfiscais nf
            LEFT JOIN cad_status s ON s.idStatus = nf.idStatus
            LEFT JOIN cad_correntistas cor ON cor.idCorrentista = nf.idCorrentista
            WHERE nf.idNotaFiscal = @id;

            SELECT COALESCE(Codigo,'') AS Codigo, COALESCE(DescrProduto,'') AS Descricao, COALESCE(Unidade,'') AS Unidade,
                   CAST(Quantidade AS DECIMAL(12,3)) AS Quantidade, CAST(PrecoUnitario AS DECIMAL(12,3)) AS PrecoUnitario,
                   CAST(Desconto AS DECIMAL(12,3)) AS Desconto, CAST(TotalProduto AS DECIMAL(14,3)) AS TotalProduto,
                   CAST(ICMSValor AS DECIMAL(14,3)) AS IcmsValor, CAST(ICMSValorSubst AS DECIMAL(14,3)) AS IcmsValorSt,
                   CAST(COALESCE(IPIValor,0) AS DECIMAL(14,3)) AS IpiValor, CAST(PISValor AS DECIMAL(14,2)) AS PisValor,
                   CAST(COFINSValor AS DECIMAL(14,2)) AS CofinsValor
            FROM arq_notasfiscaisitens WHERE idNotaFiscal = @id ORDER BY idNotaFiscalItem;
            """;
        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, new { id }, cancellationToken: ct));
        Nota? header = await multi.ReadSingleOrDefaultAsync<Nota>();
        if (header is null) return null;
        var itens = (await multi.ReadAsync<NotaItem>()).AsList();
        return header with { Itens = itens };
    }

    public async Task<bool> ExisteDoPedidoAsync(int idPedido, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        int n = await cnn.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM arq_notasfiscais WHERE idPedido = @idPedido", new { idPedido }, cancellationToken: ct));
        return n > 0;
    }

    public async Task ExcluirDoPedidoAsync(int idPedido, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        await cnn.ExecuteAsync(new CommandDefinition("""
            DELETE h FROM arq_notasfiscaishistorico h
            JOIN arq_notasfiscais n ON n.idNotaFiscal = h.idNotaFiscal WHERE n.idPedido = @idPedido
            """, new { idPedido }, tx, cancellationToken: ct));
        await cnn.ExecuteAsync(new CommandDefinition("""
            DELETE i FROM arq_notasfiscaisitens i
            JOIN arq_notasfiscais n ON n.idNotaFiscal = i.idNotaFiscal WHERE n.idPedido = @idPedido
            """, new { idPedido }, tx, cancellationToken: ct));
        // Estorna o Livro Fiscal (itens + cabeçalho) das notas deste pedido — vínculo por idNFe + idEmpresa
        // (arq_livrofiscal não tem idPedido). Roda ANTES do DELETE da nota, que só ocorre no fim.
        await cnn.ExecuteAsync(new CommandDefinition("""
            DELETE lfi FROM arq_livrofiscalitens lfi
            JOIN arq_livrofiscal lf ON lf.idLivroFiscal = lfi.idLivroFiscal
            JOIN arq_notasfiscais n ON n.idNFe = lf.idNFe AND n.idEmpresa = lf.idEmpresa
            WHERE n.idPedido = @idPedido
            """, new { idPedido }, tx, cancellationToken: ct));
        await cnn.ExecuteAsync(new CommandDefinition("""
            DELETE lf FROM arq_livrofiscal lf
            JOIN arq_notasfiscais n ON n.idNFe = lf.idNFe AND n.idEmpresa = lf.idEmpresa
            WHERE n.idPedido = @idPedido
            """, new { idPedido }, tx, cancellationToken: ct));

        // Remove o lançamento contábil automático da nota (Documento = idNFe, sem vínculo de baixa).
        await cnn.ExecuteAsync(new CommandDefinition("""
            DELETE l FROM arq_lancto l
            JOIN arq_notasfiscais n ON n.idPedido = @idPedido AND l.Documento = CAST(n.idNFe AS CHAR)
            WHERE COALESCE(l.idCReceberPARC,0) = 0 AND COALESCE(l.idCPagarPARC,0) = 0
            """, new { idPedido }, tx, cancellationToken: ct));
        await cnn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM arq_notasfiscais WHERE idPedido = @idPedido", new { idPedido }, tx, cancellationToken: ct));

        await tx.CommitAsync(ct);
    }

    public async Task<int> GerarDoPedidoAsync(int idPedido, CancellationToken ct = default)
    {
        // DataEmissao no legado é string "yyyy-MM-dd HH:mm:ss" (não epoch).
        string dataEmissao = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        // Empresa emitente = a do pedido; fallback na empresa configurada (ContabilOptions) p/ pedidos sem empresa.
        int empresa = await cnn.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COALESCE(NULLIF(idEmpresa,0), @padrao) FROM arq_pedidos WHERE idPedido = @idPedido",
            new { idPedido, padrao = contabil.IdEmpresa }, tx, cancellationToken: ct));

        int numero = await ProximoNumeroAsync(cnn, tx, empresa, ct);

        const string insHeader = """
            INSERT INTO arq_notasfiscais
                (idStatus, idPedido, idEmpresa, idCorrentista, idNatureza1, idNatureza2, idVendedor, idFormaPagto, idFormulaPagto,
                 idTransportador, idUF, CFOP1, CFOP2, Natureza, Modelo, Serie, idNFe, DataEmissao, Desconto, Frete, Seguro, Despesas,
                 ICMSBaseCalc, ICMSValor, ICMSBaseCalcSubst, ICMSValorSubst, ICMSIsento, ICMSOutros, IPIBaseCalc, IPIValor,
                 INSS, PIS, COFINS, TotalProduto, TotalNota, ClienteNome, ClienteFantasia, ClienteCNPJ_CPF, ClienteIE_RG)
            SELECT CASE WHEN st.idRotina = 53 THEN 200 ELSE 53 END, p.idPedido, @empresa, p.idCorrentista, p.idNatureza1, COALESCE(p.idNatureza2,0), p.idVendedor, p.idFormaPagto, p.idFormulaPagto,
                   p.idTransportador, p.idUF, COALESCE(n.CFOP,''), COALESCE(n2.CFOP,''), COALESCE(n.NATUREZA,''), '55', '1', @numero, @dataEmissao,
                   p.Desconto, p.Frete, p.Seguro, p.Despesas, p.ICMSBaseCalc, p.ICMSValor, p.ICMSBaseCalcSubst, p.ICMSValorSubst,
                   p.ICMSIsento, p.ICMSOutros, p.IPIBaseCalc, p.IPIValor, p.INSSValor, p.PIS, p.COFINS, p.TotalProduto, p.TotalPedido,
                   COALESCE(cor.RazaoSocial,''), COALESCE(cor.NomeFantasia,''), COALESCE(cor.CNPJ_CPF,''), COALESCE(cor.IE_RG,'')
            -- Status: entrada de fornecedor (pedido de rotina 53) nasce 200 "Confirmado de Fornecedor" (fiel ao legado
            -- NF_FORNECEDOR_STATUS_CONFIRMADO); saída nasce 53 (Ativa).
            FROM arq_pedidos p
            LEFT JOIN cad_status st ON st.idStatus = p.idStatus
            LEFT JOIN cad_naturezas n ON n.idNatureza = p.idNatureza1
            LEFT JOIN cad_naturezas n2 ON n2.idNatureza = p.idNatureza2
            LEFT JOIN cad_correntistas cor ON cor.idCorrentista = p.idCorrentista
            WHERE p.idPedido = @idPedido;
            SELECT LAST_INSERT_ID();
            """;
        long notaId = await cnn.ExecuteScalarAsync<long>(new CommandDefinition(
            insHeader, new { idPedido, numero, dataEmissao, empresa }, tx, cancellationToken: ct));

        const string insItens = """
            INSERT INTO arq_notasfiscaisitens
                (idNotaFiscal, idProduto, idUnidade, idNatureza, idSitTrib, Unidade, Codigo, DescrProduto, CFOP,
                 Quantidade, PrecoUnitario, Desconto, TotalProduto, ICMSAliquota, ICMSIncidencia, ICMSBaseCalc, ICMSValor,
                 ICMSBaseCalcSubst, ICMSValorSubst, IPIBaseCalc, IPIAliquota, IPIIncidencia, IPIValor, idSitTribPIS,
                 PISIncidencia, PISBasecalc, PISAliquota, PISValor, idSitTribCOFINS, COFINSIncidencia, COFINSBasecalc,
                 COFINSAliquota, COFINSValor, idSitTribIPI, IVA, idCSOSN, CSOSN)
            SELECT @notaId, i.idProduto, i.idUnidade, i.idNatureza, i.idSitTrib, i.Unidade, i.Codigo, i.Descricao, COALESCE(n.CFOP,''),
                   i.Quantidade, i.PrecoUnitario, i.Desconto, i.TotalProduto, i.ICMSAliquota, i.ICMSIncidencia, i.ICMSBaseCalc, i.ICMSValor,
                   i.ICMSBaseCalcSubst, i.ICMSValorSubst, i.IPIBaseCalc, i.IPIAliquota, i.IPIIncidencia, i.IPIValor, i.idSitTribPIS,
                   i.PISIncidencia, i.PISBasecalc, i.PISAliquota, i.PISValor, i.idSitTribCOFINS, i.COFINSIncidencia, i.COFINSBasecalc,
                   i.COFINSAliquota, i.COFINSValor, i.idSitTribIPI, i.IVA, i.idCSOSN, i.CSOSN
            FROM arq_pedidositens i
            LEFT JOIN cad_naturezas n ON n.idNatureza = i.idNatureza
            WHERE i.idPedido = @idPedido;
            """;
        await cnn.ExecuteAsync(new CommandDefinition(insItens, new { notaId, idPedido }, tx, cancellationToken: ct));

        // LIVRO FISCAL (arq_livrofiscal + itens) — fiel ao clsLPedido.funGravaLivroFiscal: a nota recém-gerada
        // alimenta o livro com idStatus 185, totais de ICMS/IPI e CFOP1. É a FONTE da apuração ICMS/IPI (sem
        // isto não há o que apurar). Os tributos vão em arq_livrofiscalitens (Tributo bit: 0=ICMS | 1=IPI).
        await GravarLivroFiscalAsync(cnn, tx, notaId, ct);

        // Lançamento contábil AUTOMÁTICO da operação (extensão p/ a contabilidade ampla): usa o par
        // débito/crédito da transação contábil do pedido (fallback na transação da natureza). Só posta se o par existir.
        var contabilOp = await cnn.QuerySingleOrDefaultAsync(new CommandDefinition("""
            SELECT t.idContaDeb AS Deb, t.idContaCred AS Cred,
                   COALESCE(NULLIF(p.idTransContabil,0), n.IDTRANSCONTABIL, 0) AS Trans,
                   CAST(COALESCE(p.TotalPedido,0) AS DECIMAL(14,2)) AS Total,
                   TRIM(COALESCE(n.NATUREZA,'')) AS Natureza,
                   TRIM(COALESCE(NULLIF(cor.RazaoSocial,''), cor.NomeFantasia, '')) AS Nome
            FROM arq_pedidos p
            LEFT JOIN cad_naturezas n ON n.idNatureza = p.idNatureza1
            LEFT JOIN cad_correntistas cor ON cor.idCorrentista = p.idCorrentista
            LEFT JOIN cad_transcontabil t ON t.idTransContabil = COALESCE(NULLIF(p.idTransContabil,0), n.IDTRANSCONTABIL)
            WHERE p.idPedido = @idPedido
            """, new { idPedido }, tx, cancellationToken: ct));
        if (contabilOp is not null)
        {
            int deb = Convert.ToInt32(contabilOp.Deb ?? 0), cred = Convert.ToInt32(contabilOp.Cred ?? 0);
            decimal total = Convert.ToDecimal(contabilOp.Total);
            if (deb > 0 && cred > 0 && total > 0)
            {
                string hist = $"{(string)contabilOp.Natureza} - {(string)contabilOp.Nome}".Trim(' ', '-');
                await cnn.ExecuteAsync(new CommandDefinition("""
                    INSERT INTO arq_lancto (idGUID, idStatus, idEmpresa, idContaDeb, idContaCred, idTransContabil,
                        Historico, DataLancto, DataInclusao, ValorLancto, TotalDebito, TotalCredito, Documento)
                    VALUES (UUID(), @status, @empresa, @deb, @cred, @trans, @hist, @data, @data, @valor, @valor, @valor, @doc)
                    """, new
                {
                    status = contabil.StatusLancto,
                    empresa,
                    deb,
                    cred,
                    trans = Convert.ToInt32(contabilOp.Trans),
                    hist = hist.Length > 60 ? hist[..60] : hist,
                    data = DateTimeOffset.Now.ToUnixTimeSeconds(),
                    valor = total,
                    doc = numero.ToString(),
                }, tx, cancellationToken: ct));
            }
        }

        // Peso bruto/líquido = Σ(quantidade × peso do produto) — grava na nota e no pedido (fiel clsPedido 11277).
        await cnn.ExecuteAsync(new CommandDefinition("""
            UPDATE arq_notasfiscais nf
            JOIN (SELECT i.idPedido,
                         SUM(i.Quantidade * COALESCE(pr.PesoBruto,0))   AS pb,
                         SUM(i.Quantidade * COALESCE(pr.PesoLiquido,0)) AS pl
                  FROM arq_pedidositens i JOIN cad_produtos pr ON pr.idProduto = i.idProduto
                  WHERE i.idPedido = @idPedido) ag ON ag.idPedido = nf.idPedido
            SET nf.PesoBruto = ag.pb, nf.PesoLiquido = ag.pl
            WHERE nf.idNotaFiscal = @notaId
            """, new { idPedido, notaId }, tx, cancellationToken: ct));
        await cnn.ExecuteAsync(new CommandDefinition("""
            UPDATE arq_pedidos p
            JOIN (SELECT i.idPedido,
                         SUM(i.Quantidade * COALESCE(pr.PesoBruto,0))   AS pb,
                         SUM(i.Quantidade * COALESCE(pr.PesoLiquido,0)) AS pl
                  FROM arq_pedidositens i JOIN cad_produtos pr ON pr.idProduto = i.idProduto
                  WHERE i.idPedido = @idPedido) ag ON ag.idPedido = p.idPedido
            SET p.PesoBruto = ag.pb, p.PesoLiquido = ag.pl
            WHERE p.idPedido = @idPedido
            """, new { idPedido }, tx, cancellationToken: ct));

        await tx.CommitAsync(ct);
        return numero;
    }

    /// <summary>Próximo número da NF para a empresa: cad_empresas.UltimaNota+1 (atômico na transação).
    /// Rede de segurança (empresa fora de cad_empresas) = MAX(idNFe)+1 por empresa.</summary>
    private static async Task<int> ProximoNumeroAsync(MySqlConnection cnn, System.Data.Common.DbTransaction tx, int empresa, CancellationToken ct)
    {
        int afetadas = await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE cad_empresas SET UltimaNota = COALESCE(UltimaNota,0) + 1 WHERE idEmpresa = @empresa", new { empresa }, tx, cancellationToken: ct));
        if (afetadas > 0)
            return await cnn.ExecuteScalarAsync<int>(new CommandDefinition(
                "SELECT UltimaNota FROM cad_empresas WHERE idEmpresa = @empresa", new { empresa }, tx, cancellationToken: ct));
        return await cnn.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COALESCE(MAX(idNFe),0)+1 FROM arq_notasfiscais WHERE idEmpresa = @empresa", new { empresa }, tx, cancellationToken: ct));
    }

    /// <summary>Grava o cabeçalho do Livro Fiscal (arq_livrofiscal, idStatus 185) + os 2 tributos
    /// (arq_livrofiscalitens, Tributo bit 0=ICMS / 1=IPI) a partir da nota recém-inserida. Espelha o
    /// clsLPedido.funGravaLivroFiscal: DataLivroFiscal/Emissao em epoch; CNPJ só dígitos; colunas unsigned
    /// (valores fiscais ≥ 0). Fonte de dados da apuração ICMS/IPI (F2).</summary>
    private static async Task GravarLivroFiscalAsync(MySqlConnection cnn, System.Data.Common.DbTransaction tx, long notaId, CancellationToken ct)
    {
        long agora = DateTimeOffset.Now.ToUnixTimeSeconds();
        long idLivro = await cnn.ExecuteScalarAsync<long>(new CommandDefinition("""
            INSERT INTO arq_livrofiscal
                (idGUID, idStatus, idEmpresa, idCorrentista, idNatureza1, DataLivroFiscal, DtUltAtualizacao,
                 Serie, Especie, idNFe, Emissao, Despesas, Total, CFOP1,
                 TotICMSBaseCalc, TotICMSValor, TotICMSValorIsento, TotICMSValorOutros, TotICMSBaseCalcSubst, TotICMSValorSubst,
                 TotIPIBaseCalc, TotIPIValor, FreteValor, INSS, Seguro, ISSQN, CNPJ, IE, idUF)
            SELECT UUID(), 185, nf.idEmpresa, nf.idCorrentista, nf.idNatureza1, @agora, @agora,
                   COALESCE(NULLIF(nf.Serie,''),'1'), COALESCE(NULLIF(nf.Modelo,''),'55'), nf.idNFe,
                   COALESCE(UNIX_TIMESTAMP(CASE WHEN nf.DataEmissao LIKE '____-__-__%' THEN nf.DataEmissao END), @agora),
                   COALESCE(nf.Despesas,0), COALESCE(nf.TotalNota,0), COALESCE(nf.CFOP1,''),
                   COALESCE(nf.ICMSBaseCalc,0), COALESCE(nf.ICMSValor,0), COALESCE(nf.ICMSIsento,0), COALESCE(nf.ICMSOutros,0),
                   COALESCE(nf.ICMSBaseCalcSubst,0), COALESCE(nf.ICMSValorSubst,0),
                   COALESCE(nf.IPIBaseCalc,0), COALESCE(nf.IPIValor,0), COALESCE(nf.Frete,0),
                   COALESCE(nf.INSS,0), COALESCE(nf.Seguro,0), 0,
                   LEFT(REGEXP_REPLACE(COALESCE(nf.ClienteCNPJ_CPF,''),'[^0-9]',''),14),
                   LEFT(COALESCE(nf.ClienteIE_RG,''),12), COALESCE(NULLIF(nf.idUF,0),35)
            FROM arq_notasfiscais nf WHERE nf.idNotaFiscal = @notaId;
            SELECT LAST_INSERT_ID();
            """, new { agora, notaId }, tx, cancellationToken: ct));

        // Itens: 1 linha ICMS (Tributo=0) + 1 linha IPI (Tributo=1), com os totais da nota.
        await cnn.ExecuteAsync(new CommandDefinition("""
            INSERT INTO arq_livrofiscalitens
                (idLivroFiscal, Tributo, BaseCalc, Valor, ValorIsento, ValorOutros, BaseCalcSubst, ValorSubst)
            SELECT @idLivro, b'0', COALESCE(nf.ICMSBaseCalc,0), COALESCE(nf.ICMSValor,0), COALESCE(nf.ICMSIsento,0),
                   COALESCE(nf.ICMSOutros,0), COALESCE(nf.ICMSBaseCalcSubst,0), COALESCE(nf.ICMSValorSubst,0)
            FROM arq_notasfiscais nf WHERE nf.idNotaFiscal = @notaId
            UNION ALL
            SELECT @idLivro, b'1', COALESCE(nf.IPIBaseCalc,0), COALESCE(nf.IPIValor,0), 0, 0, 0, 0
            FROM arq_notasfiscais nf WHERE nf.idNotaFiscal = @notaId;
            """, new { idLivro, notaId }, tx, cancellationToken: ct));
    }

    public async Task<int?> GerarReferenciadaAsync(NotaReferenciadaInput input, CancellationToken ct = default)
    {
        string dataEmissao = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        var orig = await cnn.QuerySingleOrDefaultAsync(new CommandDefinition(
            "SELECT idEmpresa, idPedido, idNFe, COALESCE(CFOP1,'') AS Cfop, CAST(COALESCE(TotalProduto,0) AS DECIMAL(14,2)) AS TotalProduto, CAST(COALESCE(TotalNota,0) AS DECIMAL(14,2)) AS TotalNota FROM arq_notasfiscais WHERE idNotaFiscal = @id",
            new { id = input.IdOriginal }, tx, cancellationToken: ct));
        if (orig is null) { await tx.RollbackAsync(ct); return null; }
        int empresa = Convert.ToInt32(orig.idEmpresa); if (empresa <= 0) empresa = contabil.IdEmpresa;
        int idPedidoOrig = Convert.ToInt32(orig.idPedido);

        int numero = await ProximoNumeroAsync(cnn, tx, empresa, ct);

        bool devol = input.Tipo == TipoNotaRef.Devolucao;
        string tipoNF = devol ? "0" : "1";                                   // devolução = entrada
        string nfComp = input.Tipo == TipoNotaRef.Complementar ? "S" : "N";
        string natureza = input.Tipo switch { TipoNotaRef.Complementar => "COMPLEMENTAR", TipoNotaRef.Ajuste => "AJUSTE", _ => "DEVOLUCAO" };
        string cfop = devol ? (string.IsNullOrWhiteSpace(input.Cfop) ? "1202" : input.Cfop.Trim()) : (string)orig.Cfop;
        decimal totalProduto = devol ? Convert.ToDecimal(orig.TotalProduto) : 0m;
        decimal totalNota = devol ? Convert.ToDecimal(orig.TotalNota) : input.Valor;

        // Cabeçalho da nova nota: copia o snapshot da original + marca finalidade e referência.
        long notaId = await cnn.ExecuteScalarAsync<long>(new CommandDefinition("""
            INSERT INTO arq_notasfiscais
                (idStatus, idPedido, idEmpresa, idCorrentista, idNatureza1, idVendedor, idFormaPagto, idFormulaPagto,
                 idTransportador, idUF, CFOP1, Natureza, Modelo, Serie, idNFe, DataEmissao, idTipoNF, NFComplementar,
                 NFReferencia, idChaveNFRef, Referencia, ReferenciaSerie, ReferenciaNumero, ReferenciaEmissao,
                 TotalProduto, TotalNota, ClienteNome, ClienteFantasia, ClienteCNPJ_CPF, ClienteIE_RG, Observacao1)
            SELECT 53, 0, @empresa, o.idCorrentista, o.idNatureza1, o.idVendedor, o.idFormaPagto, o.idFormulaPagto,
                   o.idTransportador, o.idUF, @cfop, @natureza, '55', '1', @numero, @dataEmissao, @tipoNF, @nfComp,
                   o.idNotaFiscal, COALESCE(o.idChaveNFe,''), CAST(o.idNFe AS CHAR), COALESCE(o.Serie,''), CAST(o.idNFe AS CHAR), COALESCE(o.DataEmissao,''),
                   @totalProduto, @totalNota, COALESCE(o.ClienteNome,''), COALESCE(o.ClienteFantasia,''), COALESCE(o.ClienteCNPJ_CPF,''), COALESCE(o.ClienteIE_RG,''), @obs
            FROM arq_notasfiscais o WHERE o.idNotaFiscal = @orig;
            SELECT LAST_INSERT_ID();
            """, new { empresa, cfop, natureza, numero, dataEmissao, tipoNF, nfComp, totalProduto, totalNota, obs = input.Observacao ?? "", orig = input.IdOriginal }, tx, cancellationToken: ct));

        if (devol)
        {
            // Copia os itens da original (CFOP = devolução).
            await cnn.ExecuteAsync(new CommandDefinition("""
                INSERT INTO arq_notasfiscaisitens
                    (idNotaFiscal, idProduto, idUnidade, idNatureza, idSitTrib, Unidade, Codigo, DescrProduto, CFOP,
                     Quantidade, PrecoUnitario, Desconto, TotalProduto, ICMSAliquota, ICMSIncidencia, ICMSBaseCalc, ICMSValor,
                     ICMSBaseCalcSubst, ICMSValorSubst, IPIBaseCalc, IPIAliquota, IPIIncidencia, IPIValor, idSitTribPIS,
                     PISIncidencia, PISBasecalc, PISAliquota, PISValor, idSitTribCOFINS, COFINSIncidencia, COFINSBasecalc,
                     COFINSAliquota, COFINSValor, idSitTribIPI, IVA, idCSOSN, CSOSN)
                SELECT @notaId, idProduto, idUnidade, idNatureza, idSitTrib, Unidade, Codigo, DescrProduto, @cfop,
                       Quantidade, PrecoUnitario, Desconto, TotalProduto, ICMSAliquota, ICMSIncidencia, ICMSBaseCalc, ICMSValor,
                       ICMSBaseCalcSubst, ICMSValorSubst, IPIBaseCalc, IPIAliquota, IPIIncidencia, IPIValor, idSitTribPIS,
                       PISIncidencia, PISBasecalc, PISAliquota, PISValor, idSitTribCOFINS, COFINSIncidencia, COFINSBasecalc,
                       COFINSAliquota, COFINSValor, idSitTribIPI, IVA, idCSOSN, CSOSN
                FROM arq_notasfiscaisitens WHERE idNotaFiscal = @orig;
                """, new { notaId, cfop, orig = input.IdOriginal }, tx, cancellationToken: ct));

            // Reverte estoque: a mercadoria volta (entrada) por item, com linha no ledger.
            long agora = DateTimeOffset.Now.ToUnixTimeSeconds();
            var itens = (await cnn.QueryAsync(new CommandDefinition(
                "SELECT idProduto, idUnidade, CAST(Quantidade AS DECIMAL(14,3)) AS Quantidade, COALESCE(Unidade,'') AS Unidade FROM arq_notasfiscaisitens WHERE idNotaFiscal = @notaId",
                new { notaId }, tx, cancellationToken: ct))).AsList();
            foreach (var it in itens)
            {
                int idProduto = Convert.ToInt32(it.idProduto);
                decimal qtd = Convert.ToDecimal(it.Quantidade);
                decimal saldoAnt = await cnn.ExecuteScalarAsync<decimal>(new CommandDefinition(
                    "SELECT COALESCE(QuantEstoque,0) FROM cad_produtos WHERE idProduto = @idProduto", new { idProduto }, tx, cancellationToken: ct));
                decimal saldoAtual = saldoAnt + qtd;
                await cnn.ExecuteAsync(new CommandDefinition(
                    "UPDATE cad_produtos SET QuantEstoque = @saldoAtual WHERE idProduto = @idProduto", new { saldoAtual, idProduto }, tx, cancellationToken: ct));
                await cnn.ExecuteAsync(new CommandDefinition("""
                    INSERT INTO arq_estoque (idGUID, idProduto, idUnidade, idNatureza, Documento, Data,
                        SaldoAnterior, Entrada, Saida, SaldoAtual, Unidade, Justificativa)
                    VALUES (UUID(), @id, @un, 0, @doc, @data, @ant, @ent, 0, @atual, @unstr, 'Devolução de venda')
                    """, new { id = idProduto, un = Convert.ToInt32(it.idUnidade), doc = $"DEVOL {notaId}", data = agora, ant = saldoAnt, ent = qtd, atual = saldoAtual, unstr = (string)it.Unidade }, tx, cancellationToken: ct));
            }

            // Estorna o financeiro da venda original (cancela o título a receber do pedido de origem).
            if (idPedidoOrig > 0)
            {
                await cnn.ExecuteAsync(new CommandDefinition(
                    "UPDATE arq_creceber SET idStatus = 34, DataAtualizacao = @agora WHERE idPedido = @po", new { agora, po = idPedidoOrig }, tx, cancellationToken: ct));
                await cnn.ExecuteAsync(new CommandDefinition(
                    "UPDATE arq_creceberitens SET idStatus = 34 WHERE idCReceber IN (SELECT idCReceber FROM arq_creceber WHERE idPedido = @po)", new { po = idPedidoOrig }, tx, cancellationToken: ct));
            }
        }

        await tx.CommitAsync(ct);
        return (int)notaId;
    }

    public async Task<int?> CancelarAsync(int idNota, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        int? idPedido = await cnn.ExecuteScalarAsync<int?>(new CommandDefinition(
            "SELECT idPedido FROM arq_notasfiscais WHERE idNotaFiscal = @idNota", new { idNota }, cancellationToken: ct));
        if (idPedido is null) return null;

        await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE arq_notasfiscais SET idStatus = 55, DataCancel = @agora WHERE idNotaFiscal = @idNota",
            new { idNota, agora = DateTimeOffset.Now.ToUnixTimeSeconds() }, cancellationToken: ct));
        return idPedido;
    }
}
