using Dapper;
using MySqlConnector;
using SGe.Net.Application.Relatorios;
using SGe.Net.Domain.Common;

namespace SGe.Net.Infrastructure.Relatorios;

/// <summary>Consultas read-only dos relatórios analíticos (estoque, produção) via Dapper.</summary>
public sealed class RelatorioRepository(string connectionString) : IRelatorioRepository
{
    public async Task<PagedResult<EstoquePosicaoDto>> EstoquePosicaoAsync(string? termo, int pagina, int tamanho, CancellationToken ct = default)
    {
        pagina = pagina < 1 ? 1 : pagina;
        tamanho = tamanho is < 1 or > 5000 ? 50 : tamanho;
        bool temTermo = !string.IsNullOrWhiteSpace(termo);
        string where = temTermo ? "WHERE p.CODIGO LIKE @termo OR p.DescrEstoque LIKE @termo" : "";

        var par = new DynamicParameters();
        if (temTermo) par.Add("termo", $"%{termo!.Trim()}%");
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string sql = $"""
            SELECT COUNT(*) FROM cad_produtos p {where};
            SELECT p.idProduto AS IdProduto, COALESCE(p.CODIGO,'') AS Codigo, COALESCE(p.DescrEstoque,'') AS Produto,
                   CAST(p.QuantEstoque AS DECIMAL(14,3)) AS QuantEstoque, CAST(p.PrecoCusto AS DECIMAL(12,3)) AS PrecoCusto,
                   CAST(p.QuantEstoque * p.PrecoCusto AS DECIMAL(16,2)) AS ValorTotal
            FROM cad_produtos p {where}
            ORDER BY p.DescrEstoque
            LIMIT @limite OFFSET @offset;
            """;
        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<EstoquePosicaoDto>()).AsList();
        return new PagedResult<EstoquePosicaoDto>(itens, total, pagina, tamanho);
    }

    public async Task<IReadOnlyList<EstoqueMovimentoDto>> EstoqueMovimentoAsync(int idProduto, string dataInicio, string dataFim, CancellationToken ct = default)
    {
        const string sql = """
            SELECT COALESCE(Data,0) AS Data, COALESCE(Documento,'') AS Documento, COALESCE(Justificativa,'') AS Justificativa,
                   CAST(Entrada AS DECIMAL(14,3)) AS Entrada, CAST(Saida AS DECIMAL(14,3)) AS Saida, CAST(SaldoAtual AS DECIMAL(14,3)) AS SaldoAtual
            FROM arq_estoque
            WHERE idProduto = @idProduto AND Data BETWEEN UNIX_TIMESTAMP(@ini) AND UNIX_TIMESTAMP(@fim)
            ORDER BY idEstoque
            """;
        await using var cnn = new MySqlConnection(connectionString);
        var par = new { idProduto, ini = dataInicio + " 00:00:00", fim = dataFim + " 23:59:59" };
        var linhas = await cnn.QueryAsync<EstoqueMovimentoDto>(new CommandDefinition(sql, par, cancellationToken: ct));
        return linhas.AsList();
    }

    public async Task<IReadOnlyList<BoletimProducaoDto>> BoletimProducaoAsync(string dataInicio, string dataFim, CancellationToken ct = default)
    {
        const string sql = """
            SELECT ap.idProducao AS IdProducao, COALESCE(p.DescrEstoque,'') AS Produto,
                   CAST(ap.QuantPedida AS DECIMAL(12,2)) AS QuantPedida, CAST(ap.QuantBaixa AS DECIMAL(12,2)) AS QuantBaixa,
                   COALESCE(UNIX_TIMESTAMP(ap.DataCadastro),0) AS Data, COALESCE(s.Descricao,'') AS Status,
                   (SELECT COUNT(*) FROM arq_producaoitens i WHERE i.idProducao = ap.idProducao) AS QtdLotes
            FROM arq_producao ap
            LEFT JOIN cad_produtos p ON p.idProduto = ap.idProduto
            LEFT JOIN cad_status s ON s.idStatus = ap.idStatus
            WHERE ap.idProduto > 0 AND ap.DataCadastro BETWEEN @ini AND @fim
            ORDER BY ap.idProducao DESC
            """;
        await using var cnn = new MySqlConnection(connectionString);
        var par = new { ini = dataInicio, fim = dataFim };
        var linhas = await cnn.QueryAsync<BoletimProducaoDto>(new CommandDefinition(sql, par, cancellationToken: ct));
        return linhas.AsList();
    }
}
