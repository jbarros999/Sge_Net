using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Financeiro;

namespace SGe.Net.Infrastructure.Financeiro;

/// <summary>
/// Acesso genérico a Contas a Receber/Pagar (Dapper). As tabelas arq_creceber* e arq_cpagar* são
/// paralelas — um <see cref="Mapa"/> por <see cref="TipoConta"/> resolve nomes de tabela/PK/coluna de
/// data/status; os identificadores vêm do mapa (nunca de entrada do usuário → sem injeção).
/// </summary>
public sealed class ContaRepository(string connectionString, ContabilOptions contabil, IEmpresaAtual empresaAtual) : IContaRepository
{
    private sealed record Mapa(
        string Header, string Itens, string Parc, string Pk, string PkItem, string FkItem, string FkParc,
        string DataCol, int Pendente, int Parcial, int Quitado, string LanctoParcFk, string HistoricoBaixa,
        string ParcPk, int Cancelado);

    private static Mapa M(TipoConta t) => t == TipoConta.Receber
        ? new("arq_creceber", "arq_creceberitens", "arq_creceberitensparc", "idCReceber", "idCReceberItem",
              "idCReceber", "idCReceberItem", "DataReceber", 31, 196, 32, "idCReceberPARC", "BAIXA DE CONTAS A RECEBER", "idCReceberParc", 34)
        : new("arq_cpagar", "arq_cpagaritens", "arq_cpagaritensparc", "idCPagar", "idCPagarItem",
              "idCPagar", "idCPagarItem", "DataPagar", 27, 195, 28, "idCPagarPARC", "BAIXA DE CONTAS A PAGAR", "idCPagarParc", 30);

    private const int FormaPagtoCheque = 2;      // tab_formapagto: CHQ (Cheque)
    private const int ChequeStatusPendente = 14; // arq_cheques: status Pendente

    private static readonly Dictionary<string, string> Ordenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["vencimento"] = "DATACOL",
        ["valor"] = "c.Valor",
        ["documento"] = "c.Documento",
        ["numero"] = "PK",
        ["status"] = "s.Descricao",
    };
    private static readonly Dictionary<string, string> Filtro = new(StringComparer.OrdinalIgnoreCase)
    {
        ["numero"] = "PK",
        ["documento"] = "c.Documento",
        ["correntista"] = "COALESCE(NULLIF(cor.RazaoSocial,''), cor.NomeFantasia, '')",
        ["status"] = "s.Descricao",
        ["vencimento"] = "DATE_FORMAT(FROM_UNIXTIME(c.DATACOL),'%d/%m/%Y')",
    };

    public async Task<PagedResult<ContaListItem>> ListarAsync(ContaFiltro filtro, CancellationToken ct = default)
    {
        Mapa m = M(filtro.Tipo);
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;

        string Resolver(string expr) => expr.Replace("DATACOL", m.DataCol).Replace("PK", $"c.{m.Pk}");
        string coluna = Resolver(Ordenacao.TryGetValue(filtro.OrdenarPor, out var o) ? o : "DATACOL");
        string direcao = filtro.Descendente ? "DESC" : "ASC";

        var par = new DynamicParameters();
        string where = "WHERE c.idEmpresa = @idEmpresa";
        par.Add("idEmpresa", empresaAtual.IdEmpresa);
        if (!string.IsNullOrWhiteSpace(filtro.Termo))
        {
            where += $" AND (c.Documento LIKE @termo OR cor.RazaoSocial LIKE @termo OR c.{m.Pk} = @termoNum)";
            par.Add("termo", $"%{filtro.Termo.Trim()}%");
            par.Add("termoNum", int.TryParse(filtro.Termo.Trim(), out var n) ? n : -1);
        }
        int idx = 0;
        foreach (var (chave, valor) in filtro.Filtros ?? new Dictionary<string, string>())
        {
            if (string.IsNullOrWhiteSpace(valor) || !Filtro.TryGetValue(chave, out var expr)) continue;
            string nome = $"fcol{idx++}";
            where += $" AND {Resolver(expr)} LIKE @{nome}";
            par.Add(nome, $"%{valor.Trim()}%");
        }
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string baseSql = $"""
            FROM {m.Header} c
            LEFT JOIN cad_status s ON s.idStatus = c.idStatus
            LEFT JOIN arq_pedidos p ON p.idPedido = c.idPedido
            LEFT JOIN cad_correntistas cor ON cor.idCorrentista = COALESCE(NULLIF(p.idCorrentista,0), NULLIF(c.idDebito,0))
            {where}
            """;
        string sql = $"""
            SELECT COUNT(*) {baseSql};
            SELECT c.{m.Pk} AS Id, COALESCE(c.Documento,'') AS Documento, c.idPedido AS IdPedido,
                   COALESCE(NULLIF(p.idCorrentista,0), c.idDebito) AS IdCorrentista,
                   COALESCE(NULLIF(cor.RazaoSocial,''), cor.NomeFantasia, '') AS CorrentistaNome,
                   CAST(c.Valor AS DECIMAL(14,3)) AS Valor, COALESCE(c.{m.DataCol},0) AS DataVencimento,
                   COALESCE(s.Descricao,'') AS StatusDescricao, (c.Pago='S') AS Pago
            {baseSql}
            ORDER BY {coluna} {direcao}, c.{m.Pk} {direcao}
            LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<ContaListItem>()).AsList();
        return new PagedResult<ContaListItem>(itens, total, pagina, tamanho);
    }

    public async Task<Conta?> ObterAsync(TipoConta tipo, int id, CancellationToken ct = default)
    {
        Mapa m = M(tipo);
        string sql = $"""
            SELECT c.{m.Pk} AS Id, c.idPedido AS IdPedido, COALESCE(NULLIF(p.idCorrentista,0), c.idDebito) AS IdCorrentista,
                   COALESCE(NULLIF(cor.RazaoSocial,''), cor.NomeFantasia, '') AS CorrentistaNome,
                   COALESCE(c.Documento,'') AS Documento, CAST(c.Valor AS DECIMAL(14,3)) AS Valor,
                   COALESCE(c.{m.DataCol},0) AS DataVencimento, COALESCE(c.DataCadastro,0) AS DataCadastro,
                   c.idStatus AS IdStatus, COALESCE(s.Descricao,'') AS StatusDescricao, (c.Pago='S') AS Pago,
                   COALESCE(c.PrazoPagto,'') AS PrazoPagto, c.idFormaPagto AS IdFormaPagto,
                   c.idFormulaPagto AS IdFormulaPagto, c.idVendedor AS IdVendedor
            FROM {m.Header} c
            LEFT JOIN cad_status s ON s.idStatus = c.idStatus
            LEFT JOIN arq_pedidos p ON p.idPedido = c.idPedido
            LEFT JOIN cad_correntistas cor ON cor.idCorrentista = COALESCE(NULLIF(p.idCorrentista,0), NULLIF(c.idDebito,0))
            WHERE c.{m.Pk} = @id AND c.idEmpresa = @idEmpresa;

            SELECT {m.PkItem} AS Id, Parcela, COALESCE(DataVencto,0) AS DataVencto,
                   CAST(ValorPagar AS DECIMAL(14,3)) AS ValorPagar, CAST(ValorPendente AS DECIMAL(14,3)) AS ValorPendente,
                   CAST(ValorPago AS DECIMAL(14,3)) AS ValorPago, (Pago='S') AS Pago, idStatus AS IdStatus
            FROM {m.Itens} WHERE {m.FkItem} = @id ORDER BY Parcela;

            SELECT pc.{m.ParcPk} AS Id, pc.{m.FkParc} AS ItemId, pc.idFormaPagto AS IdFormaPagto, COALESCE(pc.idBanco,0) AS IdBanco,
                   COALESCE(pc.DataPagto,0) AS DataPagto, CAST(pc.ValorPago AS DECIMAL(14,2)) AS ValorPago,
                   CAST(COALESCE(pc.Desconto,0) AS DECIMAL(14,2)) AS Desconto, CAST(COALESCE(pc.Juros,0) AS DECIMAL(14,2)) AS Juros,
                   CAST(COALESCE(pc.Devolucao,0) AS DECIMAL(14,2)) AS Devolucao, COALESCE(chq.Cheque,'') AS NumeroCheque
            FROM {m.Parc} pc JOIN {m.Itens} it ON it.{m.PkItem} = pc.{m.FkParc}
            LEFT JOIN arq_cheques chq ON chq.idCheque = pc.idCheque
            WHERE it.{m.FkItem} = @id;
            """;
        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(
            sql, new { id, idEmpresa = empresaAtual.IdEmpresa }, cancellationToken: ct));

        Conta? header = await multi.ReadSingleOrDefaultAsync<Conta>();
        if (header is null) return null;
        var parcelas = (await multi.ReadAsync<ParcelaConta>()).AsList();
        var baixasRaw = await multi.ReadAsync<dynamic>();

        var baixasPorItem = baixasRaw
            .GroupBy(b => Convert.ToInt32(b.ItemId))
            .ToDictionary(g => g.Key, g => (IReadOnlyList<Baixa>)g.Select(b => new Baixa
            {
                Id = Convert.ToInt32(b.Id),
                IdFormaPagto = Convert.ToInt32(b.IdFormaPagto),
                IdBanco = Convert.ToInt32(b.IdBanco),
                DataPagto = Convert.ToInt64(b.DataPagto),
                ValorPago = Convert.ToDecimal(b.ValorPago),
                Desconto = Convert.ToDecimal(b.Desconto),
                Juros = Convert.ToDecimal(b.Juros),
                Devolucao = Convert.ToDecimal(b.Devolucao),
                NumeroCheque = (string)b.NumeroCheque,
            }).ToList());

        var parcelasComBaixas = parcelas
            .Select(pa => pa with { Baixas = baixasPorItem.GetValueOrDefault(pa.Id, []) })
            .ToList();
        return header with { Parcelas = parcelasComBaixas };
    }

    public async Task<bool> ExisteDoPedidoAsync(TipoConta tipo, int idPedido, CancellationToken ct = default)
    {
        Mapa m = M(tipo);
        await using var cnn = new MySqlConnection(connectionString);
        int n = await cnn.ExecuteScalarAsync<int>(new CommandDefinition(
            $"SELECT COUNT(*) FROM {m.Header} WHERE idPedido = @idPedido AND idEmpresa = @idEmpresa",
            new { idPedido, idEmpresa = empresaAtual.IdEmpresa }, cancellationToken: ct));
        return n > 0;
    }

    public async Task<int> GerarDoPedidoAsync(TipoConta tipo, GeracaoConta c, CancellationToken ct = default)
    {
        Mapa m = M(tipo);
        long agora = DateTimeOffset.Now.ToUnixTimeSeconds();
        long primeiroVencto = c.Parcelas.Count > 0 ? c.Parcelas.Min(p => p.DataVencto) : agora;

        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        string insHeader = $"""
            INSERT INTO {m.Header}
                (idStatus, idEmpresa, idVendedor, idPedido, idFormulaPagto, idFormaPagto, Documento,
                 DataCadastro, {m.DataCol}, Valor, PrazoPagto, Historico, Pago)
            VALUES
                (@status, @IdEmpresa, @IdVendedor, @IdPedido, @IdFormulaPagto, @IdFormaPagto, '',
                 @agora, @vencto, @Valor, @PrazoPagto, @Historico, 'N');
            SELECT LAST_INSERT_ID();
            """;
        var par = new DynamicParameters(new
        {
            status = m.Pendente,
            IdEmpresa = empresaAtual.IdEmpresa,
            c.IdVendedor,
            c.IdPedido,
            c.IdFormulaPagto,
            c.IdFormaPagto,
            agora,
            vencto = primeiroVencto,
            c.Valor,
            PrazoPagto = c.PrazoPagto ?? "",
            Historico = c.Historico ?? "",
        });
        long id = await cnn.ExecuteScalarAsync<long>(new CommandDefinition(insHeader, par, tx, cancellationToken: ct));

        if (c.Parcelas.Count > 0)
        {
            string insItem = $"""
                INSERT INTO {m.Itens} ({m.FkItem}, idStatus, Parcela, DataVencto, ValorPagar, ValorPendente, ValorPago, Pago)
                VALUES (@id, @status, @Parcela, @DataVencto, @Valor, @Valor, 0, 'N')
                """;
            var linhas = c.Parcelas.Select(p => new { id, status = m.Pendente, p.Parcela, p.DataVencto, p.Valor }).ToList();
            await cnn.ExecuteAsync(new CommandDefinition(insItem, linhas, tx, cancellationToken: ct));
        }

        await tx.CommitAsync(ct);
        return (int)id;
    }

    public async Task<int> CriarAvulsoAsync(TipoConta tipo, ContaAvulsa d, CancellationToken ct = default)
    {
        Mapa m = M(tipo);
        long agora = DateTimeOffset.Now.ToUnixTimeSeconds();
        long primeiroVencto = d.Parcelas.Count > 0 ? d.Parcelas.Min(p => p.DataVencto) : agora;

        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        // Cabeçalho avulso: idPedido=0, correntista em idDebito (fiel ao legado), Pendente.
        string insHeader = $"""
            INSERT INTO {m.Header}
                (idStatus, idEmpresa, idVendedor, idPedido, idDebito, idTipoDocto, idFormulaPagto, idFormaPagto,
                 idTransContabil, Documento, DataCadastro, {m.DataCol}, DataCompetencia, Valor, PrazoPagto, Historico, Pago)
            VALUES
                (@status, @empresa, @vendedor, 0, @correntista, @tipoDocto, @formula, @forma,
                 @trans, @documento, @agora, @vencto, @competencia, @valor, @prazo, @historico, 'N');
            SELECT LAST_INSERT_ID();
            """;
        long id = await cnn.ExecuteScalarAsync<long>(new CommandDefinition(insHeader, new
        {
            status = m.Pendente,
            empresa = empresaAtual.IdEmpresa,
            vendedor = d.IdVendedor,
            correntista = d.IdCorrentista,
            tipoDocto = d.IdTipoDocto,
            formula = d.IdFormulaPagto,
            forma = d.IdFormaPagto,
            trans = d.IdTransContabil,
            documento = d.Documento,
            agora,
            vencto = primeiroVencto,
            competencia = d.DataCompetencia > 0 ? d.DataCompetencia : agora,
            valor = d.Valor,
            prazo = d.PrazoPagto ?? "",
            historico = d.Historico ?? "",
        }, tx, cancellationToken: ct));

        string insItem = $"""
            INSERT INTO {m.Itens} ({m.FkItem}, idStatus, Parcela, DataVencto, ValorPagar, ValorPendente, ValorPago, Pago)
            VALUES (@id, @status, @Parcela, @DataVencto, @Valor, @Valor, 0, 'N')
            """;
        var linhas = d.Parcelas.Select(p => new { id, status = m.Pendente, p.Parcela, p.DataVencto, p.Valor }).ToList();
        await cnn.ExecuteAsync(new CommandDefinition(insItem, linhas, tx, cancellationToken: ct));

        await tx.CommitAsync(ct);
        return (int)id;
    }

    public async Task CancelarDoPedidoAsync(int idPedido, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        long agora = DateTimeOffset.Now.ToUnixTimeSeconds();
        await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE arq_creceber SET idStatus = 34, DataAtualizacao = @agora WHERE idPedido = @idPedido AND idEmpresa = @idEmpresa",
            new { idPedido, idEmpresa = empresaAtual.IdEmpresa, agora }, cancellationToken: ct));
        await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE arq_cpagar SET idStatus = 30, DataAtualizacao = @agora WHERE idPedido = @idPedido AND idEmpresa = @idEmpresa",
            new { idPedido, idEmpresa = empresaAtual.IdEmpresa, agora }, cancellationToken: ct));
    }

    public async Task ExcluirDoPedidoAsync(int idPedido, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        // Receber: parcelas → itens → título (cascata por idPedido).
        await cnn.ExecuteAsync(new CommandDefinition("""
            DELETE pp FROM arq_creceberitensparc pp
            JOIN arq_creceberitens i ON i.idCReceberItem = pp.idCReceberItem
            JOIN arq_creceber c ON c.idCReceber = i.idCReceber
            WHERE c.idPedido = @idPedido AND c.idEmpresa = @idEmpresa
            """, new { idPedido, idEmpresa = empresaAtual.IdEmpresa }, tx, cancellationToken: ct));
        await cnn.ExecuteAsync(new CommandDefinition("""
            DELETE i FROM arq_creceberitens i
            JOIN arq_creceber c ON c.idCReceber = i.idCReceber
            WHERE c.idPedido = @idPedido AND c.idEmpresa = @idEmpresa
            """, new { idPedido, idEmpresa = empresaAtual.IdEmpresa }, tx, cancellationToken: ct));
        await cnn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM arq_creceber WHERE idPedido = @idPedido AND idEmpresa = @idEmpresa",
            new { idPedido, idEmpresa = empresaAtual.IdEmpresa }, tx, cancellationToken: ct));

        // Pagar: idem.
        await cnn.ExecuteAsync(new CommandDefinition("""
            DELETE pp FROM arq_cpagaritensparc pp
            JOIN arq_cpagaritens i ON i.idCPagarItem = pp.idCPagarItem
            JOIN arq_cpagar c ON c.idCPagar = i.idCPagar
            WHERE c.idPedido = @idPedido AND c.idEmpresa = @idEmpresa
            """, new { idPedido, idEmpresa = empresaAtual.IdEmpresa }, tx, cancellationToken: ct));
        await cnn.ExecuteAsync(new CommandDefinition("""
            DELETE i FROM arq_cpagaritens i
            JOIN arq_cpagar c ON c.idCPagar = i.idCPagar
            WHERE c.idPedido = @idPedido AND c.idEmpresa = @idEmpresa
            """, new { idPedido, idEmpresa = empresaAtual.IdEmpresa }, tx, cancellationToken: ct));
        await cnn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM arq_cpagar WHERE idPedido = @idPedido AND idEmpresa = @idEmpresa",
            new { idPedido, idEmpresa = empresaAtual.IdEmpresa }, tx, cancellationToken: ct));

        await tx.CommitAsync(ct);
    }

    public async Task DefinirDocumentoDoPedidoAsync(int idPedido, string documento, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE arq_creceber SET Documento = @documento WHERE idPedido = @idPedido AND idEmpresa = @idEmpresa",
            new { idPedido, documento, idEmpresa = empresaAtual.IdEmpresa }, cancellationToken: ct));
        await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE arq_cpagar SET Documento = @documento WHERE idPedido = @idPedido AND idEmpresa = @idEmpresa",
            new { idPedido, documento, idEmpresa = empresaAtual.IdEmpresa }, cancellationToken: ct));
    }

    public async Task<InfoParcela?> ObterInfoParcelaAsync(TipoConta tipo, int idParcela, CancellationToken ct = default)
    {
        Mapa m = M(tipo);
        await using var cnn = new MySqlConnection(connectionString);
        var row = await cnn.QuerySingleOrDefaultAsync(new CommandDefinition($"""
            SELECT CAST(it.ValorPendente AS DECIMAL(14,3)) AS Pendente, COALESCE(c.DataCadastro,0) AS Emissao,
                   COALESCE(NULLIF(cor.RazaoSocial,''), cor.NomeFantasia, '') AS Nome, COALESCE(c.Documento,'') AS Documento
            FROM {m.Itens} it
            JOIN {m.Header} c ON c.{m.Pk} = it.{m.FkItem}
            LEFT JOIN arq_pedidos p ON p.idPedido = c.idPedido
            LEFT JOIN cad_correntistas cor ON cor.idCorrentista = COALESCE(NULLIF(p.idCorrentista,0), NULLIF(c.idDebito,0))
            WHERE it.{m.PkItem} = @idParcela AND c.idEmpresa = @idEmpresa
            """, new { idParcela, idEmpresa = empresaAtual.IdEmpresa }, cancellationToken: ct));
        if (row is null) return null;
        return new InfoParcela(Convert.ToDecimal(row.Pendente), Convert.ToInt64(row.Emissao), (string)row.Nome, (string)row.Documento);
    }

    public async Task<bool> BaixarAsync(TipoConta tipo, int idParcela, BaixaInput baixa, CancellationToken ct = default)
    {
        Mapa m = M(tipo);
        long agora = DateTimeOffset.Now.ToUnixTimeSeconds();
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        // Carrega a parcela + dados do título (p/ histórico/documento do lançamento).
        var item = await cnn.QuerySingleOrDefaultAsync(new CommandDefinition($"""
            SELECT it.{m.FkItem} AS HeaderId, CAST(it.ValorPagar AS DECIMAL(14,3)) AS ValorPagar,
                   COALESCE(c.Documento,'') AS Documento, COALESCE(NULLIF(p.idCorrentista,0), c.idDebito) AS IdCorrentista,
                   COALESCE(c.idPedido,0) AS IdPedido,
                   COALESCE(NULLIF(cor.RazaoSocial,''), cor.NomeFantasia, '') AS Nome
            FROM {m.Itens} it
            JOIN {m.Header} c ON c.{m.Pk} = it.{m.FkItem}
            LEFT JOIN arq_pedidos p ON p.idPedido = c.idPedido
            LEFT JOIN cad_correntistas cor ON cor.idCorrentista = COALESCE(NULLIF(p.idCorrentista,0), NULLIF(c.idDebito,0))
            WHERE it.{m.PkItem} = @idParcela AND c.idEmpresa = @idEmpresa
            """, new { idParcela, idEmpresa = empresaAtual.IdEmpresa }, tx, cancellationToken: ct));
        if (item is null) { await tx.RollbackAsync(ct); return false; }
        int headerId = Convert.ToInt32(item.HeaderId);
        decimal valorPagar = Convert.ToDecimal(item.ValorPagar);
        string documento = (string)item.Documento;
        int idCorrentista = Convert.ToInt32(item.IdCorrentista);
        int idPedido = Convert.ToInt32(item.IdPedido);
        string nome = (string)item.Nome;

        // 1) registra a baixa (pago + desconto/juros/devolução + contabilização escolhida)
        int proxParc = await cnn.ExecuteScalarAsync<int>(new CommandDefinition(
            $"SELECT COALESCE(MAX(Parc),0)+1 FROM {m.Parc} WHERE {m.FkParc} = @idParcela", new { idParcela }, tx, cancellationToken: ct));
        int baixaId = (int)await cnn.ExecuteScalarAsync<long>(new CommandDefinition($"""
            INSERT INTO {m.Parc} ({m.FkParc}, idFormaPagto, idBanco, idTransContabil, idContaDeb, idContaCred,
                Parc, DataPagto, ValorPago, Desconto, Juros, Devolucao, NFDevolucao, Observacao)
            VALUES (@idParcela, @forma, @banco, @trans, @deb, @cred,
                @parc, @data, @valor, @desc, @juros, @devol, @nf, @obs);
            SELECT LAST_INSERT_ID();
            """, new
        {
            idParcela,
            forma = baixa.IdFormaPagto,
            banco = baixa.IdBanco,
            trans = baixa.IdTransContabil,
            deb = baixa.IdContaDeb,
            cred = baixa.IdContaCred,
            parc = proxParc,
            data = baixa.DataPagto,
            valor = baixa.ValorPago,
            desc = baixa.Desconto,
            juros = baixa.Juros,
            devol = baixa.Devolucao,
            nf = baixa.NfDevolucao ?? "",
            obs = baixa.Observacao ?? "",
        }, tx, cancellationToken: ct));

        // 1b) forma = cheque → registra o cheque em arq_cheques (emitido na CPagar / recebido na CReceber)
        // com status Pendente e vincula via {m.Parc}.idCheque. No CReceber também grava arq_cheques.idCReceberParc.
        if (baixa.IdFormaPagto == FormaPagtoCheque && !string.IsNullOrWhiteSpace(baixa.NumeroCheque))
        {
            long bomPara = baixa.DataChequeBomPara > 0 ? baixa.DataChequeBomPara : baixa.DataPagto;
            int parcReceber = tipo == TipoConta.Receber ? baixaId : 0;
            long idCheque = await cnn.ExecuteScalarAsync<long>(new CommandDefinition("""
                INSERT INTO arq_cheques (idStatus, idBanco, idCorrentista, idCReceberParc, idPedido, Cheque, Emitente, Valor,
                    DataEmissao, DataVencimento, DataBomPara, Observacao)
                VALUES (@status, @banco, @correntista, @parcReceber, @idPedido, @cheque, @emitente, @valor,
                    @emissao, @bomPara, @bomPara, @obs);
                SELECT LAST_INSERT_ID();
                """, new
            {
                status = ChequeStatusPendente,
                banco = baixa.IdBanco,
                correntista = idCorrentista,
                parcReceber,
                idPedido,
                cheque = baixa.NumeroCheque.Trim(),
                emitente = nome,
                valor = baixa.ValorPago,
                emissao = baixa.DataPagto,
                bomPara,
                obs = m.HistoricoBaixa,
            }, tx, cancellationToken: ct));

            await cnn.ExecuteAsync(new CommandDefinition(
                $"UPDATE {m.Parc} SET idCheque = @idCheque WHERE {m.ParcPk} = @baixaId",
                new { idCheque, baixaId }, tx, cancellationToken: ct));
        }

        // 2) recalcula a parcela: recebido = Σ(pago + desconto + devolução); JUROS não entra (fiel ao legado).
        var soma = await cnn.QuerySingleAsync(new CommandDefinition(
            $"SELECT CAST(COALESCE(SUM(ValorPago),0) AS DECIMAL(14,3)) AS Pago, CAST(COALESCE(SUM(ValorPago+Desconto+Devolucao),0) AS DECIMAL(14,3)) AS Recebido FROM {m.Parc} WHERE {m.FkParc} = @idParcela",
            new { idParcela }, tx, cancellationToken: ct));
        decimal pago = Convert.ToDecimal(soma.Pago);
        decimal recebido = Convert.ToDecimal(soma.Recebido);
        decimal pendente = valorPagar - recebido;
        if (pendente < 0) pendente = 0;
        bool quitada = recebido >= valorPagar - 0.001m;

        await cnn.ExecuteAsync(new CommandDefinition(
            $"UPDATE {m.Itens} SET ValorPago = @pago, ValorPendente = @pendente, Pago = @flag, idStatus = @status, DataPagto = @data WHERE {m.PkItem} = @idParcela",
            new { idParcela, pago, pendente, flag = quitada ? "S" : "N", status = quitada ? m.Quitado : m.Parcial, data = baixa.DataPagto },
            tx, cancellationToken: ct));

        // 3) status do título
        var tot = await cnn.QuerySingleAsync(new CommandDefinition(
            $"SELECT COUNT(*) AS n, SUM(Pago='S') AS pagas FROM {m.Itens} WHERE {m.FkItem} = @headerId", new { headerId }, tx, cancellationToken: ct));
        int n = Convert.ToInt32(tot.n);
        int pagas = tot.pagas is null ? 0 : Convert.ToInt32(tot.pagas);
        int statusTitulo = pagas == 0 ? m.Pendente : pagas >= n ? m.Quitado : m.Parcial;
        await cnn.ExecuteAsync(new CommandDefinition(
            $"UPDATE {m.Header} SET idStatus = @status, Pago = @pago, DataAtualizacao = @agora WHERE {m.Pk} = @headerId",
            new { headerId, status = statusTitulo, pago = pagas >= n ? "S" : "N", agora }, tx, cancellationToken: ct));

        // 4) lançamento(s) contábil(eis) em arq_lancto — principal (+juros); desconto/juros se configurados.
        await GerarLanctosAsync(cnn, tx, tipo, m, baixa, baixaId, nome, documento, baixa.DataPagto, ct);

        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> EstornarBaixaAsync(TipoConta tipo, int idBaixa, CancellationToken ct = default)
    {
        Mapa m = M(tipo);
        long agora = DateTimeOffset.Now.ToUnixTimeSeconds();
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        // Acha a parcela (item), o título e o cheque (se a baixa foi por cheque) da baixa.
        var bx = await cnn.QuerySingleOrDefaultAsync(new CommandDefinition(
            $"SELECT pc.{m.FkParc} AS IdParcela, it.{m.FkItem} AS HeaderId, CAST(it.ValorPagar AS DECIMAL(14,3)) AS ValorPagar, COALESCE(pc.idCheque,0) AS IdCheque " +
            $"FROM {m.Parc} pc JOIN {m.Itens} it ON it.{m.PkItem} = pc.{m.FkParc} " +
            $"JOIN {m.Header} h ON h.{m.Pk} = it.{m.FkItem} " +
            $"WHERE pc.{m.ParcPk} = @idBaixa AND h.idEmpresa = @idEmpresa",
            new { idBaixa, idEmpresa = empresaAtual.IdEmpresa }, tx, cancellationToken: ct));
        if (bx is null) { await tx.RollbackAsync(ct); return false; }
        int idParcela = Convert.ToInt32(bx.IdParcela);
        int headerId = Convert.ToInt32(bx.HeaderId);
        decimal valorPagar = Convert.ToDecimal(bx.ValorPagar);
        int idCheque = Convert.ToInt32(bx.IdCheque);

        // Apaga os lançamentos contábeis da baixa, o cheque vinculado (se houver) e a própria baixa.
        await cnn.ExecuteAsync(new CommandDefinition(
            $"DELETE FROM arq_lancto WHERE {m.LanctoParcFk} = @idBaixa", new { idBaixa }, tx, cancellationToken: ct));
        if (idCheque > 0)
            await cnn.ExecuteAsync(new CommandDefinition(
                "DELETE FROM arq_cheques WHERE idCheque = @idCheque", new { idCheque }, tx, cancellationToken: ct));
        await cnn.ExecuteAsync(new CommandDefinition(
            $"DELETE FROM {m.Parc} WHERE {m.ParcPk} = @idBaixa", new { idBaixa }, tx, cancellationToken: ct));

        // Recalcula a parcela com as baixas restantes (recebido = pago+desconto+devolução).
        var soma = await cnn.QuerySingleAsync(new CommandDefinition(
            $"SELECT CAST(COALESCE(SUM(ValorPago),0) AS DECIMAL(14,3)) AS Pago, CAST(COALESCE(SUM(ValorPago+Desconto+Devolucao),0) AS DECIMAL(14,3)) AS Recebido FROM {m.Parc} WHERE {m.FkParc} = @idParcela",
            new { idParcela }, tx, cancellationToken: ct));
        decimal pago = Convert.ToDecimal(soma.Pago);
        decimal recebido = Convert.ToDecimal(soma.Recebido);
        decimal pendente = valorPagar - recebido;
        if (pendente < 0) pendente = 0;
        bool quitada = recebido >= valorPagar - 0.001m;
        int statusParc = quitada ? m.Quitado : recebido > 0 ? m.Parcial : m.Pendente;

        await cnn.ExecuteAsync(new CommandDefinition(
            $"UPDATE {m.Itens} SET ValorPago = @pago, ValorPendente = @pendente, Pago = @flag, idStatus = @status WHERE {m.PkItem} = @idParcela",
            new { idParcela, pago, pendente, flag = quitada ? "S" : "N", status = statusParc }, tx, cancellationToken: ct));

        // Recalcula o status do título.
        var tot = await cnn.QuerySingleAsync(new CommandDefinition(
            $"SELECT COUNT(*) AS n, SUM(Pago='S') AS pagas FROM {m.Itens} WHERE {m.FkItem} = @headerId", new { headerId }, tx, cancellationToken: ct));
        int n = Convert.ToInt32(tot.n);
        int pagas = tot.pagas is null ? 0 : Convert.ToInt32(tot.pagas);
        int statusTitulo = pagas == 0 ? m.Pendente : pagas >= n ? m.Quitado : m.Parcial;
        await cnn.ExecuteAsync(new CommandDefinition(
            $"UPDATE {m.Header} SET idStatus = @status, Pago = @pago, DataAtualizacao = @agora WHERE {m.Pk} = @headerId",
            new { headerId, status = statusTitulo, pago = pagas >= n ? "S" : "N", agora }, tx, cancellationToken: ct));

        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> TituloTemBaixasAsync(TipoConta tipo, int id, CancellationToken ct = default)
    {
        Mapa m = M(tipo);
        await using var cnn = new MySqlConnection(connectionString);
        int n = await cnn.ExecuteScalarAsync<int>(new CommandDefinition($"""
            SELECT COUNT(*) FROM {m.Parc} pc
            JOIN {m.Itens} it ON it.{m.PkItem} = pc.{m.FkParc}
            JOIN {m.Header} c ON c.{m.Pk} = it.{m.FkItem}
            WHERE it.{m.FkItem} = @id AND c.idEmpresa = @idEmpresa
            """, new { id, idEmpresa = empresaAtual.IdEmpresa }, cancellationToken: ct));
        return n > 0;
    }

    public async Task<bool> CancelarTituloAsync(TipoConta tipo, int id, CancellationToken ct = default)
    {
        Mapa m = M(tipo);
        long agora = DateTimeOffset.Now.ToUnixTimeSeconds();
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        // Cabeçalho → Cancelada (fiel ao subDelete do legado).
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            $"UPDATE {m.Header} SET idStatus = @canc, Pago = 'N', DataAtualizacao = @agora WHERE {m.Pk} = @id AND idEmpresa = @idEmpresa",
            new { id, idEmpresa = empresaAtual.IdEmpresa, canc = m.Cancelado, agora }, tx, cancellationToken: ct));
        if (linhas == 0) { await tx.RollbackAsync(ct); return false; }

        // Itens → Cancelada.
        await cnn.ExecuteAsync(new CommandDefinition(
            $"UPDATE {m.Itens} SET idStatus = @canc WHERE {m.FkItem} = @id",
            new { id, canc = m.Cancelado }, tx, cancellationToken: ct));

        await tx.CommitAsync(ct);
        return true;
    }

    /// <summary>Gera os lançamentos da baixa (fiel ao legado): principal usa as contas escolhidas na baixa,
    /// valor = pago + juros; desconto e juros geram lançamentos próprios SE configurados (contas != 0).</summary>
    private async Task GerarLanctosAsync(MySqlConnection cnn, System.Data.Common.DbTransaction tx, TipoConta tipo,
        Mapa m, BaixaInput b, int baixaId, string nome, string documento, long data, CancellationToken ct)
    {
        if (b.IdTransContabil > 0 && b.IdContaDeb > 0 && b.IdContaCred > 0 && (b.ValorPago + b.Juros) > 0)
            await InserirLanctoAsync(cnn, tx, m, baixaId, b.IdContaDeb, b.IdContaCred, b.IdTransContabil,
                $"{m.HistoricoBaixa} - {nome.ToUpperInvariant()}", b.ValorPago + b.Juros, documento, data, ct);

        if (b.Desconto > 0)
        {
            var (deb, cred, trans) = contabil.Desconto(tipo);
            if (deb > 0 && cred > 0 && trans > 0)
                await InserirLanctoAsync(cnn, tx, m, baixaId, deb, cred, trans, m.HistoricoBaixa, b.Desconto, documento, data, ct);
        }
        if (b.Juros > 0)
        {
            var (deb, cred, trans) = contabil.Juros(tipo);
            if (deb > 0 && cred > 0 && trans > 0)
                await InserirLanctoAsync(cnn, tx, m, baixaId, deb, cred, trans, m.HistoricoBaixa, b.Juros, documento, data, ct);
        }
    }

    private async Task InserirLanctoAsync(MySqlConnection cnn, System.Data.Common.DbTransaction tx, Mapa m, int baixaId,
        int deb, int cred, int trans, string historico, decimal valor, string documento, long data, CancellationToken ct)
    {
        await cnn.ExecuteAsync(new CommandDefinition($"""
            INSERT INTO arq_lancto (idGUID, idStatus, idEmpresa, idContaDeb, idContaCred, idTransContabil,
                Historico, DataLancto, DataInclusao, ValorLancto, TotalDebito, TotalCredito, Documento, {m.LanctoParcFk})
            VALUES (UUID(), @status, @empresa, @deb, @cred, @trans,
                @hist, @data, @data, @valor, @valor, @valor, @doc, @baixaId)
            """, new
        {
            status = contabil.StatusLancto,
            empresa = empresaAtual.IdEmpresa,
            deb,
            cred,
            trans,
            hist = historico.Length > 60 ? historico[..60] : historico,
            data,
            valor,
            doc = documento.Length > 36 ? documento[..36] : documento,
            baixaId,
        }, tx, cancellationToken: ct));
    }
}
