using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Empresas;
using SGe.Net.Domain.Common;

namespace SGe.Net.Infrastructure.Empresas;

/// <summary>
/// Emitente (cad_empresas). O endereço — ausente em cad_empresas (idCorrentista costuma ser nulo) —
/// vem do snapshot da última nota da empresa (campos Empresa* de arq_notasfiscais); cUF via cad_uf.Sigla.
/// </summary>
public sealed class EmpresaRepository(string connectionString, IEmpresaAtual empresaAtual) : IEmpresaRepository
{
    public async Task<IReadOnlyList<EmpresaLoginOpcao>> ListarOpcoesLoginAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT idEmpresa AS Id, COALESCE(RAZAOSOCIAL,'') AS RazaoSocial
            FROM cad_empresas
            ORDER BY RAZAOSOCIAL, idEmpresa
            """;
        await using var cnn = new MySqlConnection(connectionString);
        var itens = await cnn.QueryAsync<EmpresaLoginOpcao>(
            new CommandDefinition(sql, cancellationToken: ct));
        return itens.AsList();
    }
    public async Task<Emitente?> ObterEmitenteAsync(int idEmpresa, CancellationToken ct = default)
    {
        const string sql = """
            SELECT e.idEmpresa AS IdEmpresa, COALESCE(e.CNPJ_CPF,'') AS Cnpj, COALESCE(e.IE_RG,'') AS Ie,
                   COALESCE(e.IM,'') AS Im, COALESCE(e.RAZAOSOCIAL,'') AS RazaoSocial, COALESCE(e.NOMEFANTASIA,'') AS Fantasia,
                   CAST(COALESCE(NULLIF(e.CRT,''),'3') AS SIGNED) AS Crt, COALESCE(e.UltimaNota,0) AS UltimaNota,
                   COALESCE(s.EmpresaLogradouro,'') AS Logradouro, COALESCE(s.EmpresaNumero,'') AS Numero,
                   COALESCE(s.EmpresaBairro,'') AS Bairro, COALESCE(s.EmpresaidMunicipio,0) AS CodMunicipio,
                   COALESCE(s.EmpresaMunicipio,'') AS Municipio, COALESCE(s.EmpresaUF,'') AS Uf,
                   COALESCE(s.EmpresaCEP,'') AS Cep, COALESCE(s.EmpresaTelefone,'') AS Telefone,
                   COALESCE(uf.idUF,0) AS CodUf
            FROM cad_empresas e
            LEFT JOIN (
                SELECT idEmpresa, EmpresaLogradouro, EmpresaNumero, EmpresaBairro, EmpresaidMunicipio,
                       EmpresaMunicipio, EmpresaUF, EmpresaCEP, EmpresaTelefone
                FROM arq_notasfiscais
                WHERE idEmpresa = @idEmpresa AND EmpresaUF IS NOT NULL AND EmpresaUF <> ''
                ORDER BY idNotaFiscal DESC LIMIT 1
            ) s ON s.idEmpresa = e.idEmpresa
            LEFT JOIN cad_uf uf ON uf.Sigla = s.EmpresaUF
            WHERE e.idEmpresa = @idEmpresa
            """;
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.QuerySingleOrDefaultAsync<Emitente>(
            new CommandDefinition(sql, new { idEmpresa }, cancellationToken: ct));
    }

    public async Task<int> ProximoNumeroNotaAsync(int idEmpresa, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);
        await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE cad_empresas SET UltimaNota = COALESCE(UltimaNota,0) + 1 WHERE idEmpresa = @idEmpresa",
            new { idEmpresa }, tx, cancellationToken: ct));
        int numero = await cnn.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COALESCE(UltimaNota,0) FROM cad_empresas WHERE idEmpresa = @idEmpresa",
            new { idEmpresa }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return numero;
    }

    // --- CRUD da Empresa (rotina 117) ---

    private static readonly Dictionary<string, string> ColunasOrdenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["razaoSocial"] = "e.RAZAOSOCIAL",
        ["codigo"] = "e.CODIGO",
        ["nomeFantasia"] = "e.NOMEFANTASIA",
        ["cnpjCpf"] = "e.CNPJ_CPF",
        ["status"] = "s.Descricao",
    };

    public async Task<Domain.Common.PagedResult<EmpresaListItem>> ListarAsync(EmpresaFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        string coluna = ColunasOrdenacao.TryGetValue(filtro.OrdenarPor, out var col) ? col : "e.RAZAOSOCIAL";
        string direcao = filtro.Descendente ? "DESC" : "ASC";
        bool temTermo = !string.IsNullOrWhiteSpace(filtro.Termo);
        string where = "WHERE e.idEmpresa = @idEmpresa";
        if (temTermo)
            where += " AND (e.RAZAOSOCIAL LIKE @termo OR e.NOMEFANTASIA LIKE @termo OR e.CNPJ_CPF LIKE @termo OR e.CODIGO LIKE @termo)";

        var par = new DynamicParameters();
        par.Add("idEmpresa", empresaAtual.IdEmpresa);
        if (temTermo) par.Add("termo", $"%{filtro.Termo!.Trim()}%");
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string sql = $"""
            SELECT COUNT(*) FROM cad_empresas e {where};
            SELECT e.idEmpresa AS Id, COALESCE(e.CODIGO,'') AS Codigo, COALESCE(e.RAZAOSOCIAL,'') AS RazaoSocial,
                   COALESCE(e.NOMEFANTASIA,'') AS NomeFantasia, COALESCE(e.CNPJ_CPF,'') AS CnpjCpf,
                   CAST(COALESCE(NULLIF(e.CRT,''),'1') AS SIGNED) AS Crt, COALESCE(s.Descricao,'') AS StatusDescricao
            FROM cad_empresas e
            LEFT JOIN cad_status s ON s.idStatus = e.idStatus
            {where}
            ORDER BY {coluna} {direcao}, e.idEmpresa {direcao}
            LIMIT @limite OFFSET @offset;
            """;
        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<EmpresaListItem>()).AsList();
        return new Domain.Common.PagedResult<EmpresaListItem>(itens, total, pagina, tamanho);
    }

    public async Task<EmpresaDetalhe?> ObterAsync(int id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT idEmpresa AS Id, COALESCE(CODIGO,'') AS Codigo, COALESCE(RAZAOSOCIAL,'') AS RazaoSocial,
                   COALESCE(NOMEFANTASIA,'') AS NomeFantasia, COALESCE(LOCAL,'') AS Local, COALESCE(CNPJ_CPF,'') AS CnpjCpf,
                   COALESCE(IE_RG,'') AS IeRg, COALESCE(IM,'') AS Im, idNatJuridica AS IdNatJuridica,
                   CAST(COALESCE(NULLIF(CRT,''),'1') AS SIGNED) AS Crt, COALESCE(CSOSN,'') AS Csosn,
                   CAST(AliqPermSN AS DECIMAL(5,2)) AS AliqPermSn, CAST(CreditoICMS AS DECIMAL(9,2)) AS CreditoIcms,
                   CAST(AliqMatPrima AS DECIMAL(9,2)) AS AliqMatPrima, CAST(AliqPISEnt AS DECIMAL(5,2)) AS AliqPisEnt,
                   CAST(AliqPISSai AS DECIMAL(5,2)) AS AliqPisSai, CAST(AliqCOFINSEnt AS DECIMAL(5,2)) AS AliqCofinsEnt,
                   CAST(AliqCOFINSSai AS DECIMAL(5,2)) AS AliqCofinsSai, COALESCE(EmailSMTP,'') AS EmailSmtp,
                   COALESCE(ServidorSMTP,'') AS ServidorSmtp, COALESCE(PortaSMTP,'') AS PortaSmtp,
                   (SSLSMTP = 'S') AS SslSmtp, '' AS SenhaSmtp, (TransContabil = 'S') AS TransContabil,
                   COALESCE(Observacoes,'') AS Observacoes, COALESCE(UltimaNota,0) AS UltimaNota
            FROM cad_empresas WHERE idEmpresa = @id AND idEmpresa = @empresaAtual
            """;
        await using var cnn = new MySqlConnection(connectionString);
        return await cnn.QuerySingleOrDefaultAsync<EmpresaDetalhe>(
            new CommandDefinition(sql, new { id, empresaAtual = empresaAtual.IdEmpresa }, cancellationToken: ct));
    }

    public async Task<int> CriarAsync(EmpresaDetalhe e, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO cad_empresas
                (idGUID, idStatus, idCategoria, idNatJuridica, CODIGO, RAZAOSOCIAL, NOMEFANTASIA, LOCAL, CNPJ_CPF, IE_RG, IM,
                 CRT, CSOSN, AliqPermSN, CreditoICMS, AliqMatPrima, AliqPISEnt, AliqPISSai, AliqCOFINSEnt, AliqCOFINSSai,
                 EmailSMTP, ServidorSMTP, PortaSMTP, SSLSMTP, SenhaSMTP, TransContabil, Observacoes)
            VALUES
                (UUID(), 0, 0, @IdNatJuridica, @Codigo, @RazaoSocial, @NomeFantasia, @Local, @CnpjCpf, @IeRg, @Im,
                 @Crt, @Csosn, @AliqPermSn, @CreditoIcms, @AliqMatPrima, @AliqPisEnt, @AliqPisSai, @AliqCofinsEnt, @AliqCofinsSai,
                 @EmailSmtp, @ServidorSmtp, @PortaSmtp, @Ssl, @SenhaSmtp, @Trans, @Observacoes);
            SELECT LAST_INSERT_ID();
            """;
        await using var cnn = new MySqlConnection(connectionString);
        return (int)await cnn.ExecuteScalarAsync<long>(new CommandDefinition(sql, Parametros(e), cancellationToken: ct));
    }

    public async Task<bool> AtualizarAsync(int id, EmpresaDetalhe e, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE cad_empresas SET
                idNatJuridica=@IdNatJuridica, CODIGO=@Codigo, RAZAOSOCIAL=@RazaoSocial, NOMEFANTASIA=@NomeFantasia,
                LOCAL=@Local, CNPJ_CPF=@CnpjCpf, IE_RG=@IeRg, IM=@Im, CRT=@Crt, CSOSN=@Csosn, AliqPermSN=@AliqPermSn,
                CreditoICMS=@CreditoIcms, AliqMatPrima=@AliqMatPrima, AliqPISEnt=@AliqPisEnt, AliqPISSai=@AliqPisSai,
                AliqCOFINSEnt=@AliqCofinsEnt, AliqCOFINSSai=@AliqCofinsSai, EmailSMTP=@EmailSmtp, ServidorSMTP=@ServidorSmtp,
                PortaSMTP=@PortaSmtp, SSLSMTP=@Ssl,
                SenhaSMTP=CASE WHEN @SenhaSmtp = '' THEN SenhaSMTP ELSE @SenhaSmtp END,
                TransContabil=@Trans, Observacoes=@Observacoes
            WHERE idEmpresa=@id AND idEmpresa=@empresaAtual
            """;
        var par = Parametros(e);
        par.Add("id", id);
        par.Add("empresaAtual", empresaAtual.IdEmpresa);
        await using var cnn = new MySqlConnection(connectionString);
        int n = await cnn.ExecuteAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        return n > 0;
    }

    private static DynamicParameters Parametros(EmpresaDetalhe e)
    {
        var par = new DynamicParameters();
        par.Add("Codigo", e.Codigo?.Trim() ?? "");
        par.Add("RazaoSocial", e.RazaoSocial?.Trim() ?? "");
        par.Add("NomeFantasia", e.NomeFantasia?.Trim() ?? "");
        par.Add("Local", e.Local?.Trim() ?? "");
        par.Add("CnpjCpf", e.CnpjCpf?.Trim() ?? "");
        par.Add("IeRg", e.IeRg?.Trim() ?? "");
        par.Add("Im", e.Im?.Trim() ?? "");
        par.Add("IdNatJuridica", e.IdNatJuridica);
        par.Add("Crt", e.Crt is 1 or 2 or 3 ? e.Crt.ToString() : "1"); // enum('1','2','3')
        par.Add("Csosn", string.IsNullOrWhiteSpace(e.Csosn) ? "101" : e.Csosn.Trim());
        par.Add("AliqPermSn", e.AliqPermSn);
        par.Add("CreditoIcms", e.CreditoIcms);
        par.Add("AliqMatPrima", e.AliqMatPrima);
        par.Add("AliqPisEnt", e.AliqPisEnt);
        par.Add("AliqPisSai", e.AliqPisSai);
        par.Add("AliqCofinsEnt", e.AliqCofinsEnt);
        par.Add("AliqCofinsSai", e.AliqCofinsSai);
        par.Add("EmailSmtp", e.EmailSmtp?.Trim() ?? "");
        par.Add("ServidorSmtp", e.ServidorSmtp?.Trim() ?? "");
        par.Add("PortaSmtp", string.IsNullOrWhiteSpace(e.PortaSmtp) ? "587" : e.PortaSmtp.Trim());
        par.Add("Ssl", e.SslSmtp ? "S" : "N");
        par.Add("SenhaSmtp", e.SenhaSmtp ?? "");
        par.Add("Trans", e.TransContabil ? "S" : "N");
        par.Add("Observacoes", e.Observacoes ?? "");
        return par;
    }
}
