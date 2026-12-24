using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Producao;

namespace SGe.Net.Infrastructure.Producao;

/// <summary>
/// Baixa de Produção (arq_producao + arq_producaoitens) via Dapper — o motor agro que amarra
/// Composição + Lotes + Estoque. Modelo: PA é produzido a partir de matérias-primas dos lotes;
/// consumir kg de um lote reduz seu saldo (kg ÷ PesoRecebido = unidades em QtdeSaida); o lote fecha
/// (221) quando esgota; o PA entra em cad_produtos.QuantEstoque pela qtde a Produzir (QuantPedida,
/// literal do legado) e o ledger arq_estoque registra Entrada = Baixa (QuantBaixa).
/// </summary>
public sealed class ProducaoRepository(string connectionString) : IProducaoRepository
{
    private static readonly Dictionary<string, string> ColunasOrdenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["data"] = "ap.DataCadastro",
        ["produto"] = "p.DescrEstoque",
        ["id"] = "ap.idProducao",
        ["status"] = "s.Descricao",
    };

    public async Task<PagedResult<ProducaoListItem>> ListarAsync(ProducaoFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        string coluna = ColunasOrdenacao.TryGetValue(filtro.OrdenarPor, out var col) ? col : "ap.DataCadastro";
        string direcao = filtro.Descendente ? "DESC" : "ASC";

        bool temTermo = !string.IsNullOrWhiteSpace(filtro.Termo);
        // Só OPs agro (idProduto > 0); o legado industrial ficava em arq_producao_3005 (idProduto = 0).
        string where = "WHERE ap.idProduto > 0" + (temTermo ? " AND (p.DescrEstoque LIKE @termo OR p.CODIGO LIKE @termo OR ap.idProducao LIKE @termo)" : "");

        var par = new DynamicParameters();
        if (temTermo) par.Add("termo", $"%{filtro.Termo!.Trim()}%");
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string sql = $"""
            SELECT COUNT(*) FROM arq_producao ap LEFT JOIN cad_produtos p ON p.idProduto = ap.idProduto {where};
            SELECT ap.idProducao AS Id, COALESCE(p.CODIGO,'') AS CodigoProduto, COALESCE(p.DescrEstoque,'') AS Produto,
                   CAST(ap.QuantPedida AS DECIMAL(12,2)) AS QuantPedida, CAST(ap.QuantBaixa AS DECIMAL(12,2)) AS QuantBaixa,
                   COALESCE(UNIX_TIMESTAMP(ap.DataCadastro),0) AS Data,
                   COALESCE(s.Descricao,'') AS StatusDescricao, (ap.idStatus = 221) AS Produzido
            FROM arq_producao ap
            LEFT JOIN cad_produtos p ON p.idProduto = ap.idProduto
            LEFT JOIN cad_status s ON s.idStatus = ap.idStatus
            {where}
            ORDER BY {coluna} {direcao}, ap.idProducao {direcao}
            LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<ProducaoListItem>()).AsList();
        return new PagedResult<ProducaoListItem>(itens, total, pagina, tamanho);
    }

    public async Task<ProducaoDetalhe?> ObterAsync(int id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT ap.idProducao AS Id, ap.idProduto AS IdProduto, COALESCE(p.CODIGO,'') AS CodigoProduto,
                   COALESCE(p.DescrEstoque,'') AS Produto, ap.idStatus AS IdStatus,
                   CAST(ap.QuantPedida AS DECIMAL(12,2)) AS QuantPedida, CAST(ap.QuantBaixa AS DECIMAL(12,2)) AS QuantBaixa,
                   COALESCE(DATE_FORMAT(ap.DataCadastro,'%Y-%m-%d'),'') AS DataCadastro,
                   COALESCE(DATE_FORMAT(ap.DataBaixa,'%Y-%m-%d'),'') AS DataBaixa,
                   COALESCE(ap.Observacao,'') AS Observacao
            FROM arq_producao ap
            LEFT JOIN cad_produtos p ON p.idProduto = ap.idProduto
            WHERE ap.idProducao = @id;

            SELECT i.idLote AS IdLoteRecto, i.idProduto AS IdProduto, i.idUnidade AS IdUnidade,
                   CAST(i.QuantDisponivel AS DECIMAL(12,2)) AS QuantDisponivel, CAST(i.QuantProduzida AS DECIMAL(12,2)) AS QuantProduzida,
                   COALESCE(lt.LoteNumero,0) AS LoteNumero, COALESCE(p.DescrEstoque,'') AS Produto,
                   COALESCE(c.RazaoSocial,'') AS Produtor
            FROM arq_producaoitens i
            LEFT JOIN arq_loterecto lt ON lt.IdLoteRecto = i.idLote
            LEFT JOIN cad_produtos p ON p.idProduto = i.idProduto
            LEFT JOIN cad_correntistas c ON c.idCorrentista = lt.idCorrentista
            WHERE i.idProducao = @id
            ORDER BY i.idProducaoItem;
            """;
        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, new { id }, cancellationToken: ct));

        ProducaoDetalhe? mestre = await multi.ReadSingleOrDefaultAsync<ProducaoDetalhe>();
        if (mestre is null) return null;
        var itens = (await multi.ReadAsync<ItemProducao>()).AsList();
        return mestre with { Itens = itens };
    }

    public async Task<IReadOnlyList<LoteCandidato>> ListarLotesCandidatosAsync(int idProdutoPA, CancellationToken ct = default)
    {
        const string sql = """
            SELECT lt.IdLoteRecto AS IdLoteRecto, lt.LoteNumero AS LoteNumero,
                   COALESCE(UNIX_TIMESTAMP(lt.DataColheita),0) AS DataColheita,
                   i.idProduto AS IdProduto, COALESCE(p.CODIGO,'') AS CodigoProduto, COALESCE(p.DescrEstoque,'') AS Produto,
                   COALESCE(c.RazaoSocial,'') AS Produtor, i.idUnidade AS IdUnidade,
                   CAST(i.PesoRecebido AS DECIMAL(12,3)) AS PesoLote,
                   CAST(i.QtdeRecebida - i.QtdeSaida - i.QtdeProducao AS DECIMAL(12,3)) AS SaldoUnidades,
                   CAST((i.QtdeRecebida - i.QtdeSaida - i.QtdeProducao) * i.PesoRecebido AS DECIMAL(14,3)) AS DisponivelKg,
                   CAST(ci.Peso AS DECIMAL(12,3)) AS PesoItem
            FROM arq_composicao co
            JOIN arq_composicaoitens ci ON ci.idComposicao = co.idComposicao
            JOIN arq_loterectoitens i ON i.idProduto = ci.idProduto
            JOIN arq_loterecto lt ON lt.IdLoteRecto = i.idLoteRecto
            LEFT JOIN cad_produtos p ON p.idProduto = i.idProduto
            LEFT JOIN cad_correntistas c ON c.idCorrentista = lt.idCorrentista
            WHERE co.idProduto = @pa
              AND lt.idStatus = 220
              AND (i.QtdeRecebida - i.QtdeSaida - i.QtdeProducao) > 0
            ORDER BY ci.idProduto, lt.DataColheita, lt.LoteNumero
            """;
        await using var cnn = new MySqlConnection(connectionString);
        var itens = await cnn.QueryAsync<LoteCandidato>(new CommandDefinition(sql, new { pa = idProdutoPA }, cancellationToken: ct));
        return itens.AsList();
    }

    public async Task<int> BaixarAsync(ProducaoGravacao g, CancellationToken ct = default)
    {
        long agoraEpoch = DateTimeOffset.Now.ToUnixTimeSeconds();
        string hoje = DateTime.Now.ToString("yyyy-MM-dd");

        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        // 1) Header arq_producao (status Produzido).
        const string insHeader = """
            INSERT INTO arq_producao
                (idGUID, idStatus, idCorrentista, idFormula, idProduto, idUnidade, Quantidade, TotalCusto,
                 DataCriacao, DataCadastro, DataBaixa, QuantPedida, QuantBaixa, Observacao)
            VALUES
                (UUID(), @status, 0, 0, @IdProduto, 0, @QuantPedida, 0,
                 @epoch, @hoje, @hoje, @QuantPedida, @QuantBaixa, @Observacao);
            SELECT LAST_INSERT_ID();
            """;
        int idProducao = (int)await cnn.ExecuteScalarAsync<long>(new CommandDefinition(insHeader, new
        {
            status = ProducaoGravacao.StatusProduzido,
            g.IdProduto,
            g.QuantPedida,
            g.QuantBaixa,
            Observacao = g.Observacao ?? "",
            epoch = agoraEpoch,
            hoje,
        }, tx, cancellationToken: ct));

        // 2) Itens consumidos + baixa de cada lote.
        const string insItem = """
            INSERT INTO arq_producaoitens (idProducao, idLote, idProduto, idUnidade, QuantDisponivel, QuantProduzida)
            VALUES (@idProducao, @IdLoteRecto, @IdProduto, @IdUnidade, @QuantDisponivel, @QuantProduzida)
            """;
        foreach (ItemProducao it in g.Itens)
        {
            if (it.QuantProduzida <= 0) continue;
            await cnn.ExecuteAsync(new CommandDefinition(insItem, new
            {
                idProducao,
                it.IdLoteRecto,
                it.IdProduto,
                it.IdUnidade,
                it.QuantDisponivel,
                it.QuantProduzida,
            }, tx, cancellationToken: ct));

            // Baixa do lote = produzido + perda (perda também sai do lote — decisão do dono 2026-06-15),
            // em kg → unidades (÷ PesoLote). PesoPerda registra a perda em kg p/ relatório.
            decimal totalKg = it.QuantProduzida + it.QtdePerda;
            decimal consumidoUnidades = it.PesoLote > 0 ? totalKg / it.PesoLote : totalKg;
            await cnn.ExecuteAsync(new CommandDefinition("""
                UPDATE arq_loterectoitens
                SET QtdeSaida = QtdeSaida + @consumido, PesoPerda = PesoPerda + @perda
                WHERE idLoteRecto = @idLote AND idProduto = @idProduto
                """, new { consumido = consumidoUnidades, perda = it.QtdePerda, idLote = it.IdLoteRecto, idProduto = it.IdProduto },
                tx, cancellationToken: ct));

            // Fecha o lote (221) se nenhum item dele ainda tem saldo disponível.
            await cnn.ExecuteAsync(new CommandDefinition("""
                UPDATE arq_loterecto lt SET lt.idStatus = @baixado, lt.DataBaixa = @hoje
                WHERE lt.IdLoteRecto = @idLote AND lt.idStatus = @aberto
                  AND NOT EXISTS (
                      SELECT 1 FROM arq_loterectoitens i
                      WHERE i.idLoteRecto = lt.IdLoteRecto
                        AND (i.QtdeRecebida - i.QtdeSaida - i.QtdeProducao) > 0)
                """, new { baixado = ProducaoGravacao.StatusProduzido, aberto = ProducaoGravacao.StatusAberto, idLote = it.IdLoteRecto, hoje },
                tx, cancellationToken: ct));
        }

        // 3) Entrada do PA no estoque — FIEL AO LEGADO (clsBaixaProducao, decisão do dono 2026-06-16):
        //    o saldo cad_produtos.QuantEstoque cresce pela quantidade a PRODUZIR (QuantPedida, linha 1355
        //    do .cls), e SÓ DEPOIS o ledger arq_estoque é gravado lendo esse saldo já atualizado como
        //    SaldoAtual, com Entrada = Baixa (QuantBaixa) e SaldoAnterior = SaldoAtual − Baixa. Isso
        //    reproduz literalmente a inconsistência do legado (Produzir entra no saldo; o ledger
        //    movimenta apenas a Baixa) — antes usávamos Baixa no saldo, o dono pediu o comportamento literal.
        if (g.QuantPedida > 0)
        {
            decimal saldoAntes = await cnn.ExecuteScalarAsync<decimal>(new CommandDefinition(
                "SELECT CAST(COALESCE(QuantEstoque,0) AS DECIMAL(14,3)) FROM cad_produtos WHERE idProduto = @id",
                new { id = g.IdProduto }, tx, cancellationToken: ct));

            // QuantEstoque += Produzir (literal do legado), aplicado ANTES de montar o ledger.
            decimal novoEstoque = saldoAntes + g.QuantPedida;
            await cnn.ExecuteAsync(new CommandDefinition(
                "UPDATE cad_produtos SET QuantEstoque = @atual WHERE idProduto = @id",
                new { atual = novoEstoque, id = g.IdProduto }, tx, cancellationToken: ct));

            // Ledger: SaldoAtual = estoque já atualizado; Entrada = Baixa; SaldoAnterior = SaldoAtual − Baixa.
            decimal ledgerSaldoAtual = novoEstoque;
            decimal ledgerSaldoAnterior = ledgerSaldoAtual - g.QuantBaixa;
            await cnn.ExecuteAsync(new CommandDefinition("""
                INSERT INTO arq_estoque (idGUID, idProduto, idUnidade, idNatureza, Documento, Data,
                    SaldoAnterior, Entrada, Saida, SaldoAtual, Unidade, Justificativa)
                VALUES (UUID(), @id, 0, @nat, @doc, @data, @ant, @ent, 0, @atual, '',
                    'PRODUTO INCLUIDO NO ESTOQUE VIA ORDEM DE PRODUCAO')
                """, new
            {
                id = g.IdProduto,
                nat = ProducaoGravacao.NaturezaProducao,
                doc = $"OP No: {idProducao}",
                data = agoraEpoch,
                ant = ledgerSaldoAnterior,
                ent = g.QuantBaixa,
                atual = ledgerSaldoAtual,
            }, tx, cancellationToken: ct));
        }

        await tx.CommitAsync(ct);
        return idProducao;
    }

    public async Task<bool> CancelarAsync(int idProducao, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        // Cabeçalho — só cancela O.P. existente e ainda não cancelada.
        var hdr = await cnn.QuerySingleOrDefaultAsync(new CommandDefinition(
            "SELECT idProduto, idStatus, CAST(COALESCE(QuantPedida,0) AS DECIMAL(14,3)) AS QuantPedida FROM arq_producao WHERE idProducao = @id",
            new { id = idProducao }, tx, cancellationToken: ct));
        if (hdr is null) { await tx.RollbackAsync(ct); return false; }
        if (Convert.ToInt32(hdr.idStatus) == ProducaoGravacao.StatusCancelado) { await tx.RollbackAsync(ct); return false; }

        int idProduto = Convert.ToInt32(hdr.idProduto);
        decimal quantPedida = Convert.ToDecimal(hdr.QuantPedida);

        // Estorna o consumo de cada lote (devolve QtdeSaida) e reabre o lote se voltar a ter saldo.
        var itens = (await cnn.QueryAsync(new CommandDefinition(
            "SELECT idLote, idProduto, CAST(COALESCE(QuantProduzida,0) AS DECIMAL(14,3)) AS QuantProduzida FROM arq_producaoitens WHERE idProducao = @id",
            new { id = idProducao }, tx, cancellationToken: ct))).ToList();

        foreach (var it in itens)
        {
            decimal qProd = Convert.ToDecimal(it.QuantProduzida);
            if (qProd <= 0) continue;
            int idLote = Convert.ToInt32(it.idLote);
            int idProdItem = Convert.ToInt32(it.idProduto);

            decimal pesoLote = await cnn.ExecuteScalarAsync<decimal>(new CommandDefinition(
                "SELECT CAST(COALESCE(PesoRecebido,0) AS DECIMAL(14,4)) FROM arq_loterectoitens WHERE idLoteRecto = @l AND idProduto = @p LIMIT 1",
                new { l = idLote, p = idProdItem }, tx, cancellationToken: ct));
            decimal consumido = pesoLote > 0 ? qProd / pesoLote : qProd;

            await cnn.ExecuteAsync(new CommandDefinition(
                "UPDATE arq_loterectoitens SET QtdeSaida = GREATEST(QtdeSaida - @c, 0) WHERE idLoteRecto = @l AND idProduto = @p",
                new { c = consumido, l = idLote, p = idProdItem }, tx, cancellationToken: ct));

            // Reabre o lote (220) se, após o estorno, algum item dele voltou a ter saldo (inverso do fecha-221 da baixa).
            await cnn.ExecuteAsync(new CommandDefinition("""
                UPDATE arq_loterecto lt SET lt.idStatus = @aberto
                WHERE lt.IdLoteRecto = @l AND lt.idStatus = @baixado
                  AND EXISTS (
                      SELECT 1 FROM arq_loterectoitens i
                      WHERE i.idLoteRecto = lt.IdLoteRecto
                        AND (i.QtdeRecebida - i.QtdeSaida - i.QtdeProducao) > 0)
                """, new { aberto = ProducaoGravacao.StatusAberto, baixado = ProducaoGravacao.StatusProduzido, l = idLote },
                tx, cancellationToken: ct));
        }

        // Reverte a entrada do PA no estoque (espelho exato da baixa: QuantEstoque −= QuantPedida + remove o ledger).
        if (quantPedida > 0)
            await cnn.ExecuteAsync(new CommandDefinition(
                "UPDATE cad_produtos SET QuantEstoque = COALESCE(QuantEstoque,0) - @q WHERE idProduto = @id",
                new { q = quantPedida, id = idProduto }, tx, cancellationToken: ct));
        await cnn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM arq_estoque WHERE Documento = @doc",
            new { doc = $"OP No: {idProducao}" }, tx, cancellationToken: ct));

        // Status → Cancelado (mantém o registro como histórico, fiel ao subDelete do legado).
        await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE arq_producao SET idStatus = @canc WHERE idProducao = @id",
            new { canc = ProducaoGravacao.StatusCancelado, id = idProducao }, tx, cancellationToken: ct));

        await tx.CommitAsync(ct);
        return true;
    }
}
