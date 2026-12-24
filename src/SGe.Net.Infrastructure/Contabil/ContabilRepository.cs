using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Contabil;
using SGe.Net.Domain.Financeiro;

namespace SGe.Net.Infrastructure.Contabil;

/// <summary>Contabilidade (arq_lancto + cad_contas) via Dapper. Saldo de conta = SaldoInicial + Σdébitos − Σcréditos
/// (clsExtratoConta). Datas em EPOCH (int). Cobre razonete, lançamento manual, balancete e plano hierárquico.</summary>
public sealed class ContabilRepository(string connectionString, ContabilOptions contabil) : IContabilRepository
{
    public async Task<Razonete?> RazoneteAsync(RazoneteFiltro f, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);

        var conta = await cnn.QuerySingleOrDefaultAsync(new CommandDefinition(
            "SELECT Codigo, Descricao, CAST(COALESCE(SaldoInicial,0) AS DECIMAL(16,2)) AS SaldoInicial FROM cad_contas WHERE idConta = @id",
            new { id = f.IdConta }, cancellationToken: ct));
        if (conta is null) return null;

        decimal saldoInicial = Convert.ToDecimal(conta.SaldoInicial);

        // Saldo anterior ao período: SaldoInicial + (débitos antes) − (créditos antes).
        var ant = await cnn.QuerySingleAsync(new CommandDefinition("""
            SELECT
              CAST(COALESCE((SELECT SUM(ValorLancto) FROM arq_lancto WHERE idContaDeb=@id  AND DataLancto < @ini),0) AS DECIMAL(16,2)) AS Deb,
              CAST(COALESCE((SELECT SUM(ValorLancto) FROM arq_lancto WHERE idContaCred=@id AND DataLancto < @ini),0) AS DECIMAL(16,2)) AS Cred
            """, new { id = f.IdConta, ini = f.DataInicio }, cancellationToken: ct));
        decimal saldoAnterior = saldoInicial + Convert.ToDecimal(ant.Deb) - Convert.ToDecimal(ant.Cred);

        // Lançamentos do período onde a conta entra como débito ou crédito.
        var linhas = (await cnn.QueryAsync(new CommandDefinition("""
            SELECT COALESCE(DataLancto,0) AS Data, COALESCE(Historico,'') AS Historico, COALESCE(Documento,'') AS Documento,
                   CAST(CASE WHEN idContaDeb=@id  THEN ValorLancto ELSE 0 END AS DECIMAL(16,2)) AS Debito,
                   CAST(CASE WHEN idContaCred=@id THEN ValorLancto ELSE 0 END AS DECIMAL(16,2)) AS Credito
            FROM arq_lancto
            WHERE (idContaDeb=@id OR idContaCred=@id) AND DataLancto BETWEEN @ini AND @fim
            ORDER BY DataLancto, idLancto
            """, new { id = f.IdConta, ini = f.DataInicio, fim = f.DataFim }, cancellationToken: ct))).AsList();

        decimal saldo = saldoAnterior, totDeb = 0, totCred = 0;
        var resultado = new List<RazoneteLinha>(linhas.Count);
        foreach (var l in linhas)
        {
            decimal deb = Convert.ToDecimal(l.Debito), cred = Convert.ToDecimal(l.Credito);
            saldo += deb - cred; totDeb += deb; totCred += cred;
            resultado.Add(new RazoneteLinha
            {
                Data = Convert.ToInt64(l.Data),
                Historico = (string)l.Historico,
                Documento = (string)l.Documento,
                Debito = deb,
                Credito = cred,
                Saldo = saldo,
            });
        }

        return new Razonete
        {
            IdConta = f.IdConta,
            ContaCodigo = (string)conta.Codigo,
            ContaDescricao = (string)conta.Descricao,
            SaldoAnterior = saldoAnterior,
            TotalDebito = totDeb,
            TotalCredito = totCred,
            SaldoFinal = saldo,
            Linhas = resultado,
        };
    }

    public async Task<IReadOnlyList<LanctoContabil>> ListarLanctosAsync(LanctoFiltro f, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        var linhas = await cnn.QueryAsync<LanctoContabil>(new CommandDefinition("""
            SELECT l.idLancto AS Id, COALESCE(l.DataLancto,0) AS Data,
                   l.idContaDeb AS IdContaDeb, TRIM(CONCAT(COALESCE(cd.Codigo,''),' ',COALESCE(cd.Descricao,''))) AS ContaDeb,
                   l.idContaCred AS IdContaCred, TRIM(CONCAT(COALESCE(cc.Codigo,''),' ',COALESCE(cc.Descricao,''))) AS ContaCred,
                   COALESCE(l.Historico,'') AS Historico, COALESCE(l.Documento,'') AS Documento,
                   CAST(COALESCE(l.ValorLancto,0) AS DECIMAL(16,2)) AS Valor
            FROM arq_lancto l
            LEFT JOIN cad_contas cd ON cd.idConta = l.idContaDeb
            LEFT JOIN cad_contas cc ON cc.idConta = l.idContaCred
            WHERE l.DataLancto BETWEEN @ini AND @fim
              AND (@conta = 0 OR l.idContaDeb = @conta OR l.idContaCred = @conta)
            ORDER BY l.DataLancto, l.idLancto
            """, new { ini = f.DataInicio, fim = f.DataFim, conta = f.IdConta }, cancellationToken: ct));
        return linhas.AsList();
    }

    public async Task<int> CriarLanctoAsync(LanctoInput i, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return (int)await cnn.ExecuteScalarAsync<long>(new CommandDefinition("""
            INSERT INTO arq_lancto (idGUID, idStatus, idEmpresa, idContaDeb, idContaCred, idTransContabil,
                Historico, DataLancto, DataInclusao, ValorLancto, TotalDebito, TotalCredito, Documento)
            VALUES (UUID(), @status, @empresa, @deb, @cred, @trans, @hist, @data, @data, @valor, @valor, @valor, @doc);
            SELECT LAST_INSERT_ID();
            """, new
        {
            status = contabil.StatusLancto,
            empresa = contabil.IdEmpresa,
            deb = i.IdContaDeb,
            cred = i.IdContaCred,
            trans = i.IdTransContabil,
            hist = (i.Historico ?? "").Length > 60 ? i.Historico![..60] : i.Historico ?? "",
            data = i.DataLancto,
            valor = i.Valor,
            doc = (i.Documento ?? "").Length > 36 ? i.Documento![..36] : i.Documento ?? "",
        }, cancellationToken: ct));
    }

    public async Task<bool> ExcluirLanctoAsync(int idLancto, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM arq_lancto WHERE idLancto = @idLancto", new { idLancto }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<BalanceteLinha>> BalanceteAsync(long dataInicio, long dataFim, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        var rows = await cnn.QueryAsync(new CommandDefinition("""
            SELECT c.idConta, COALESCE(c.Codigo,'') AS Codigo, COALESCE(c.Descricao,'') AS Descricao, c.idNatureza AS IdNatureza,
              CAST(COALESCE(c.SaldoInicial,0)
                + COALESCE((SELECT SUM(ValorLancto) FROM arq_lancto WHERE idContaDeb=c.idConta  AND DataLancto < @ini),0)
                - COALESCE((SELECT SUM(ValorLancto) FROM arq_lancto WHERE idContaCred=c.idConta AND DataLancto < @ini),0) AS DECIMAL(16,2)) AS SaldoAnterior,
              CAST(COALESCE((SELECT SUM(ValorLancto) FROM arq_lancto WHERE idContaDeb=c.idConta  AND DataLancto BETWEEN @ini AND @fim),0) AS DECIMAL(16,2)) AS Debito,
              CAST(COALESCE((SELECT SUM(ValorLancto) FROM arq_lancto WHERE idContaCred=c.idConta AND DataLancto BETWEEN @ini AND @fim),0) AS DECIMAL(16,2)) AS Credito
            FROM cad_contas c ORDER BY c.Codigo
            """, new { ini = dataInicio, fim = dataFim }, cancellationToken: ct));
        var lista = new List<BalanceteLinha>();
        foreach (var r in rows)
        {
            decimal sa = Convert.ToDecimal(r.SaldoAnterior), deb = Convert.ToDecimal(r.Debito), cred = Convert.ToDecimal(r.Credito);
            lista.Add(new BalanceteLinha
            {
                IdConta = Convert.ToInt32(r.idConta),
                Codigo = (string)r.Codigo,
                Descricao = (string)r.Descricao,
                IdNatureza = Convert.ToInt32(r.IdNatureza),
                SaldoAnterior = sa,
                Debito = deb,
                Credito = cred,
                Saldo = sa + deb - cred,
            });
        }
        return lista;
    }

    public async Task<IReadOnlyList<PlanoContaNo>> PlanoHierarquicoAsync(long dataAte, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        var rows = (await cnn.QueryAsync(new CommandDefinition("""
            SELECT c.idConta, COALESCE(c.Codigo,'') AS Codigo, COALESCE(c.Descricao,'') AS Descricao, c.idNatureza AS IdNatureza,
              CAST(COALESCE(c.SaldoInicial,0)
                + COALESCE((SELECT SUM(ValorLancto) FROM arq_lancto WHERE idContaDeb=c.idConta  AND DataLancto <= @ate),0)
                - COALESCE((SELECT SUM(ValorLancto) FROM arq_lancto WHERE idContaCred=c.idConta AND DataLancto <= @ate),0) AS DECIMAL(16,2)) AS SaldoProprio
            FROM cad_contas c ORDER BY c.Codigo
            """, new { ate = dataAte }, cancellationToken: ct))).AsList();

        var contas = rows.Select(r => new
        {
            Id = Convert.ToInt32((object)r.idConta),
            Codigo = (string)r.Codigo,
            Descricao = (string)r.Descricao,
            IdNatureza = Convert.ToInt32((object)r.IdNatureza),
            SaldoProprio = Convert.ToDecimal((object)r.SaldoProprio),
        }).ToList();

        // Hierarquia por PREFIXO do Código (sintética é prefixo das analíticas). Sem FK de pai (fiel ao legado).
        var lista = new List<PlanoContaNo>(contas.Count);
        foreach (var c in contas)
        {
            int nivel = contas.Count(a => a.Codigo.Length < c.Codigo.Length && c.Codigo.StartsWith(a.Codigo));
            decimal consolidado = contas.Where(d => d.Codigo.StartsWith(c.Codigo)).Sum(d => d.SaldoProprio);
            lista.Add(new PlanoContaNo
            {
                IdConta = c.Id,
                Codigo = c.Codigo,
                Descricao = c.Descricao,
                IdNatureza = c.IdNatureza,
                Nivel = nivel,
                Saldo = consolidado,
            });
        }
        return lista;
    }

    public async Task<IReadOnlyDictionary<int, int>> ObterNaturezasContasAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0) return new Dictionary<int, int>();
        await using var cnn = new MySqlConnection(connectionString);
        var rows = await cnn.QueryAsync<(int IdConta, int IdNatureza)>(new CommandDefinition(
            "SELECT idConta AS IdConta, idNatureza AS IdNatureza FROM cad_contas WHERE idConta IN @ids",
            new { ids }, cancellationToken: ct));
        return rows.ToDictionary(r => r.IdConta, r => r.IdNatureza);
    }
}
