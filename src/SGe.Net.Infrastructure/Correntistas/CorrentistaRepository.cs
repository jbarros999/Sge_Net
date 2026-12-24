using Dapper;
using MySqlConnector;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Correntistas;

namespace SGe.Net.Infrastructure.Correntistas;

/// <summary>
/// Acesso a cad_correntistas + filhos (cad_enderecos/cad_contatos) via Dapper. Gravação fiel ao
/// clsCorrentista.funSave do legado: upsert do mestre + DELETE-tudo-do-correntista e reinsert dos filhos.
/// </summary>
public sealed class CorrentistaRepository(string connectionString) : ICorrentistaRepository
{
    private static readonly Dictionary<string, string> ColunasOrdenacao = new(StringComparer.OrdinalIgnoreCase)
    {
        ["razaoSocial"] = "c.RazaoSocial",
        ["codigo"] = "c.Codigo",
        ["cnpjCpf"] = "c.CNPJ_CPF",
        ["nomeFantasia"] = "c.NomeFantasia",
        ["local"] = "c.Local",
        ["status"] = "c.idStatus",
    };

    private const string ProjecaoMestre = """
        idCorrentista                  AS Id,
        COALESCE(Codigo,'')            AS Codigo,
        COALESCE(RazaoSocial,'')       AS RazaoSocial,
        COALESCE(NomeFantasia,'')      AS NomeFantasia,
        COALESCE(Local,'')             AS Local,
        COALESCE(CNPJ_CPF,'')          AS CnpjCpf,
        COALESCE(IE_RG,'')             AS IeRg,
        idStatus                       AS IdStatus,
        idCategoria                    AS IdCategoria,
        idNatJuridica                  AS IdNatJuridica,
        COALESCE(Observacao,'')        AS Observacao,
        COALESCE(CodigoBarra,'')       AS CodigoBarra,
        COALESCE(EANEntrega,'')        AS EanEntrega,
        COALESCE(EANCobranca,'')       AS EanCobranca
        """;

    private const string SqlEnderecos = """
        SELECT idEndereco AS Id, COALESCE(idCategoria,0) AS IdCategoria, idUF AS IdUf, idMunicipio AS IdMunicipio, COALESCE(idPais,0) AS IdPais,
               COALESCE(CEP,'') AS Cep, COALESCE(LOGRADOURO,'') AS Logradouro, COALESCE(NUMERO,'') AS Numero,
               COALESCE(COMPLEMENTO,'') AS Complemento, COALESCE(BAIRRO,'') AS Bairro, COALESCE(Observacao,'') AS Observacao
        FROM cad_enderecos WHERE idCorrentista = @id ORDER BY idEndereco
        """;

    private const string SqlCnaes = """
        SELECT t.idCNAE AS Id, COALESCE(t.Codigo,'') AS Codigo, COALESCE(t.Descricao,'') AS Descricao
        FROM cad_cnae cc JOIN tab_cnae t ON t.idCNAE = cc.idCategoria
        WHERE cc.idCorrentista = @id ORDER BY t.Codigo
        """;

    private const string SqlContatos = """
        SELECT idContato AS Id, idMeiosContato AS IdMeiosContato, COALESCE(NOME,'') AS Nome,
               COALESCE(CARGO,'') AS Cargo, COALESCE(MEIOCONTATO,'') AS MeioContato,
               COALESCE(CNPJ_CPF,'') AS CnpjCpf, COALESCE(Observacao,'') AS Observacao
        FROM cad_contatos WHERE idCorrentista = @id ORDER BY idContato
        """;

    private const string SqlCliente = """
        SELECT idVendedor AS IdVendedor, idTransportador AS IdTransportador, idFormaPagto AS IdFormaPagto,
               idFormulaPagto AS IdFormulaPagto, idTabPreco AS IdTabPreco,
               COALESCE(PrazoPagto,'') AS PrazoPagto, COALESCE(Referencias,'') AS Referencias,
               CAST(LimiteCredito AS DECIMAL(12,3)) AS LimiteCredito, CAST(Desconto AS DECIMAL(9,3)) AS Desconto,
               COALESCE(CodSUFRAMA,'') AS CodSuframa, COALESCE(RoteiroEntrega,'') AS RoteiroEntrega,
               COALESCE(DataUltVenda,0) AS DataUltVenda, CAST(ValorUltVenda AS DECIMAL(12,3)) AS ValorUltVenda,
               CAST(FatAnual AS DECIMAL(12,3)) AS FatAnual, CAST(BalTresUltAno AS DECIMAL(12,3)) AS BalTresUltAno
        FROM cad_clientes WHERE idCorrentista = @id LIMIT 1
        """;

    private const string SqlFornecedor = """
        SELECT idComprador AS IdComprador, idTransportador AS IdTransportador, idFormaPagto AS IdFormaPagto,
               idFormulaPagto AS IdFormulaPagto, idTabPreco AS IdTabPreco,
               COALESCE(PrazoPagto,'') AS PrazoPagto, COALESCE(Referencias,'') AS Referencias,
               CAST(LimiteCredito AS DECIMAL(12,3)) AS LimiteCredito, CAST(Desconto AS DECIMAL(9,3)) AS Desconto,
               COALESCE(DataUltCompra,0) AS DataUltCompra, CAST(ValorUltCompra AS DECIMAL(12,3)) AS ValorUltCompra,
               CAST(FatAnual AS DECIMAL(12,3)) AS FatAnual, CAST(BalTresUltAno AS DECIMAL(12,3)) AS BalTresUltAno
        FROM cad_fornecedores WHERE idCorrentista = @id LIMIT 1
        """;

    private const string SqlVendedor = """
        SELECT COALESCE(Codigo,'') AS Codigo, idCategoria AS IdCategoria, IDCOMISSAO AS IdComissao,
               CAST(COMISSAO AS DECIMAL(9,3)) AS Comissao, CAST(LimiteCredito AS DECIMAL(12,3)) AS LimiteCredito,
               COALESCE(Observacao,'') AS Observacao, COALESCE(DataUltVenda,0) AS DataUltVenda,
               CAST(ValorUltVenda AS DECIMAL(12,3)) AS ValorUltVenda
        FROM cad_vendedores WHERE idCorrentista = @id LIMIT 1
        """;

    private const string SqlComprador = """
        SELECT COALESCE(Codigo,'') AS Codigo, idCategoria AS IdCategoria, idFuncionario AS IdFuncionario,
               COALESCE(regiao,'') AS Regiao, IDCOMISSAO AS IdComissao, CAST(COMISSAO AS DECIMAL(9,3)) AS Comissao,
               CAST(LimiteCredito AS DECIMAL(12,3)) AS LimiteCredito, COALESCE(Observacao,'') AS Observacao,
               COALESCE(DataUltVenda,0) AS DataUltVenda, CAST(ValorUltVenda AS DECIMAL(12,3)) AS ValorUltVenda
        FROM cad_compradores WHERE idCorrentista = @id LIMIT 1
        """;

    private const string SqlTransportador = """
        SELECT idCategoria AS IdCategoria, COALESCE(Observacao,'') AS Observacao
        FROM cad_transportadores WHERE idCorrentista = @id LIMIT 1
        """;

    private const string SqlMeeiro = """
        SELECT idCategoria AS IdCategoria, COALESCE(Observacao,'') AS Observacao
        FROM cad_meeiros WHERE idCorrentista = @id LIMIT 1
        """;

    private const string SqlFuncionario = """
        SELECT idCategoria AS IdCategoria, idUF AS IdUf, COALESCE(Codigo,'') AS Codigo,
               COALESCE(NomeFantasia,'') AS NomeFantasia, COALESCE(RazaoSocial,'') AS RazaoSocial,
               COALESCE(CPF,'') AS Cpf, COALESCE(RG,'') AS Rg, COALESCE(CEP,'') AS Cep,
               COALESCE(Logradouro,'') AS Logradouro, COALESCE(Numero,'') AS Numero,
               COALESCE(Complemento,'') AS Complemento, COALESCE(Bairro,'') AS Bairro,
               COALESCE(Municipio,'') AS Municipio, COALESCE(Observacao,'') AS Observacao, COALESCE(Referencias,'') AS Referencias
        FROM cad_funcionarios WHERE idCorrentista = @id LIMIT 1
        """;

    public async Task<PagedResult<CorrentistaListItem>> ListarAsync(CorrentistaFiltro filtro, CancellationToken ct = default)
    {
        int pagina = filtro.Pagina < 1 ? 1 : filtro.Pagina;
        int tamanho = filtro.Tamanho is < 1 or > 500 ? 50 : filtro.Tamanho;
        string coluna = ColunasOrdenacao.TryGetValue(filtro.OrdenarPor, out var col) ? col : "c.RazaoSocial";
        string direcao = filtro.Descendente ? "DESC" : "ASC";

        bool temTermo = !string.IsNullOrWhiteSpace(filtro.Termo);
        string where = temTermo
            ? "WHERE c.RazaoSocial LIKE @termo OR c.NomeFantasia LIKE @termo OR c.Local LIKE @termo OR c.CNPJ_CPF LIKE @termo OR c.Codigo LIKE @termo"
            : "";

        var par = new DynamicParameters();
        if (temTermo) par.Add("termo", $"%{filtro.Termo!.Trim()}%");
        par.Add("limite", tamanho);
        par.Add("offset", (pagina - 1) * tamanho);

        string sql = $"""
            SELECT COUNT(*) FROM cad_correntistas c {where};
            SELECT c.idCorrentista AS Id, COALESCE(c.Codigo,'') AS Codigo, COALESCE(c.RazaoSocial,'') AS RazaoSocial,
                   COALESCE(c.NomeFantasia,'') AS NomeFantasia, COALESCE(c.Local,'') AS Local,
                   COALESCE(c.CNPJ_CPF,'') AS CnpjCpf,
                   COALESCE(s.Descricao,'') AS StatusDescricao, (c.idStatus <> 122) AS Ativo
            FROM cad_correntistas c
            LEFT JOIN cad_status s ON s.idStatus = c.idStatus
            {where}
            ORDER BY {coluna} {direcao}, c.idCorrentista {direcao}
            LIMIT @limite OFFSET @offset;
            """;

        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, par, cancellationToken: ct));
        int total = await multi.ReadSingleAsync<int>();
        var itens = (await multi.ReadAsync<CorrentistaListItem>()).AsList();
        return new PagedResult<CorrentistaListItem>(itens, total, pagina, tamanho);
    }

    public async Task<CorrentistaDetalhe?> ObterAsync(int id, CancellationToken ct = default)
    {
        string sql = $"""
            SELECT {ProjecaoMestre} FROM cad_correntistas WHERE idCorrentista = @id;
            {SqlEnderecos};
            {SqlContatos};
            {SqlCliente};
            {SqlFornecedor};
            {SqlVendedor};
            {SqlComprador};
            {SqlTransportador};
            {SqlFuncionario};
            {SqlMeeiro};
            {SqlCnaes};
            """;
        await using var cnn = new MySqlConnection(connectionString);
        await using var multi = await cnn.QueryMultipleAsync(new CommandDefinition(sql, new { id }, cancellationToken: ct));

        CorrentistaDetalhe? mestre = await multi.ReadSingleOrDefaultAsync<CorrentistaDetalhe>();
        if (mestre is null) return null;

        var enderecos = (await multi.ReadAsync<Endereco>()).AsList();
        var contatos = (await multi.ReadAsync<Contato>()).AsList();
        PapelCliente? cliente = await multi.ReadSingleOrDefaultAsync<PapelCliente>();
        PapelFornecedor? fornecedor = await multi.ReadSingleOrDefaultAsync<PapelFornecedor>();
        PapelVendedor? vendedor = await multi.ReadSingleOrDefaultAsync<PapelVendedor>();
        PapelComprador? comprador = await multi.ReadSingleOrDefaultAsync<PapelComprador>();
        PapelTransportador? transportador = await multi.ReadSingleOrDefaultAsync<PapelTransportador>();
        PapelFuncionario? funcionario = await multi.ReadSingleOrDefaultAsync<PapelFuncionario>();
        PapelMeeiro? meeiro = await multi.ReadSingleOrDefaultAsync<PapelMeeiro>();
        var cnaes = (await multi.ReadAsync<Cnae>()).AsList();
        return mestre with
        {
            Enderecos = enderecos,
            Contatos = contatos,
            Cnaes = cnaes,
            Cliente = cliente,
            Fornecedor = fornecedor,
            Vendedor = vendedor,
            Comprador = comprador,
            Transportador = transportador,
            Funcionario = funcionario,
            Meeiro = meeiro,
        };
    }

    public async Task<int> CriarAsync(CorrentistaGravacao c, CancellationToken ct = default)
    {
        long agora = DateTimeOffset.Now.ToUnixTimeSeconds();
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        const string insert = """
            INSERT INTO cad_correntistas
                (idGUID, idEmpresa, idStatus, idCategoria, idNatJuridica, Codigo, RazaoSocial, NomeFantasia,
                 Local, CNPJ_CPF, IE_RG, Observacao, CodigoBarra, EANEntrega, EANCobranca, DataCadastro)
            VALUES
                (UUID(), 0, @IdStatus, @IdCategoria, @IdNatJuridica, @Codigo, @RazaoSocial, @NomeFantasia,
                 @Local, @CnpjCpf, @IeRg, @Observacao, @CodigoBarra, @EanEntrega, @EanCobranca, @agora);
            SELECT LAST_INSERT_ID();
            """;
        var par = ParametrosMestre(c);
        par.Add("IdStatus", c.IdStatus > 0 ? c.IdStatus : CorrentistaGravacao.StatusAtivo);
        par.Add("agora", agora);

        long id = await cnn.ExecuteScalarAsync<long>(new CommandDefinition(insert, par, tx, cancellationToken: ct));

        // Código = id quando não informado (mesma regra do funSave).
        if (string.IsNullOrWhiteSpace(c.Codigo))
            await cnn.ExecuteAsync(new CommandDefinition(
                "UPDATE cad_correntistas SET Codigo = @cod WHERE idCorrentista = @id",
                new { cod = id.ToString(), id }, tx, cancellationToken: ct));

        await RegravarFilhosAsync(cnn, tx, (int)id, c, ct);
        await GravarPapeisAsync(cnn, tx, (int)id, c, ct);
        await tx.CommitAsync(ct);
        return (int)id;
    }

    public async Task<bool> AtualizarAsync(int id, CorrentistaGravacao c, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        await cnn.OpenAsync(ct);
        await using var tx = await cnn.BeginTransactionAsync(ct);

        const string update = """
            UPDATE cad_correntistas SET
                idStatus = @IdStatus, idCategoria = @IdCategoria, idNatJuridica = @IdNatJuridica,
                Codigo = @Codigo, RazaoSocial = @RazaoSocial, NomeFantasia = @NomeFantasia, Local = @Local,
                CNPJ_CPF = @CnpjCpf, IE_RG = @IeRg, Observacao = @Observacao, CodigoBarra = @CodigoBarra,
                EANEntrega = @EanEntrega, EANCobranca = @EanCobranca, DataAtualizacao = @agora
            WHERE idCorrentista = @id
            """;
        var par = ParametrosMestre(c);
        par.Add("id", id);
        par.Add("IdStatus", c.IdStatus > 0 ? c.IdStatus : CorrentistaGravacao.StatusAtivo);
        par.Add("agora", DateTimeOffset.Now.ToUnixTimeSeconds());

        int linhas = await cnn.ExecuteAsync(new CommandDefinition(update, par, tx, cancellationToken: ct));
        if (linhas == 0) { await tx.RollbackAsync(ct); return false; }

        await RegravarFilhosAsync(cnn, tx, id, c, ct);
        await GravarPapeisAsync(cnn, tx, id, c, ct);

        // Sincroniza o snapshot do cliente nas notas AINDA NÃO TRANSMITIDAS (sem chave NF-e e não canceladas):
        // notas autorizadas/transmitidas são documentos fiscais imutáveis e ficam intactas.
        await cnn.ExecuteAsync(new CommandDefinition("""
            UPDATE arq_notasfiscais
               SET ClienteNome = @RazaoSocial, ClienteFantasia = @NomeFantasia,
                   ClienteCNPJ_CPF = @CnpjCpf, ClienteIE_RG = @IeRg
             WHERE idCorrentista = @id AND COALESCE(idChaveNFe,'') = '' AND idStatus <> 55
            """, new { c.RazaoSocial, c.NomeFantasia, c.CnpjCpf, c.IeRg, id }, tx, cancellationToken: ct));

        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> InativarAsync(int id, CancellationToken ct = default)
    {
        await using var cnn = new MySqlConnection(connectionString);
        int linhas = await cnn.ExecuteAsync(new CommandDefinition(
            "UPDATE cad_correntistas SET idStatus = @inativo, DataAtualizacao = @agora WHERE idCorrentista = @id",
            new { inativo = CorrentistaGravacao.StatusInativo, agora = DateTimeOffset.Now.ToUnixTimeSeconds(), id },
            cancellationToken: ct));
        return linhas > 0;
    }

    public async Task<bool> CodigoExisteAsync(string codigo, int? idExcluir = null, CancellationToken ct = default)
    {
        string sql = "SELECT COUNT(*) FROM cad_correntistas WHERE Codigo = @codigo"
            + (idExcluir.HasValue ? " AND idCorrentista <> @idExcluir" : "");
        await using var cnn = new MySqlConnection(connectionString);
        int n = await cnn.ExecuteScalarAsync<int>(new CommandDefinition(sql, new { codigo, idExcluir }, cancellationToken: ct));
        return n > 0;
    }

    // --- helpers ---

    private static DynamicParameters ParametrosMestre(CorrentistaGravacao c)
    {
        var par = new DynamicParameters();
        par.Add("Codigo", c.Codigo?.Trim() ?? "");
        par.Add("RazaoSocial", c.RazaoSocial?.Trim() ?? "");
        par.Add("NomeFantasia", c.NomeFantasia?.Trim() ?? "");
        par.Add("Local", c.Local?.Trim() ?? "");
        par.Add("CnpjCpf", c.CnpjCpf?.Trim() ?? "");
        par.Add("IeRg", c.IeRg?.Trim() ?? "");
        par.Add("IdCategoria", c.IdCategoria);
        par.Add("IdNatJuridica", c.IdNatJuridica);
        par.Add("Observacao", c.Observacao ?? "");
        par.Add("CodigoBarra", c.CodigoBarra?.Trim() ?? "");
        par.Add("EanEntrega", c.EanEntrega?.Trim() ?? "");
        par.Add("EanCobranca", c.EanCobranca?.Trim() ?? "");
        return par;
    }

    /// <summary>DELETE-tudo-do-correntista + reinsert dos filhos (paridade com o funSave).</summary>
    private static async Task RegravarFilhosAsync(MySqlConnection cnn, System.Data.Common.DbTransaction tx,
        int idCorrentista, CorrentistaGravacao c, CancellationToken ct)
    {
        await cnn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM cad_enderecos WHERE idCorrentista = @idCorrentista", new { idCorrentista }, tx, cancellationToken: ct));
        await cnn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM cad_contatos WHERE idCorrentista = @idCorrentista", new { idCorrentista }, tx, cancellationToken: ct));
        await cnn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM cad_cnae WHERE idCorrentista = @idCorrentista", new { idCorrentista }, tx, cancellationToken: ct));

        if (c.Enderecos.Count > 0)
        {
            const string insEnd = """
                INSERT INTO cad_enderecos
                    (idCorrentista, idCategoria, idUF, idMunicipio, idPais, CEP, LOGRADOURO, NUMERO, COMPLEMENTO, BAIRRO, Observacao)
                VALUES
                    (@idCorrentista, @IdCategoria, @IdUf, @IdMunicipio, @IdPais, @Cep, @Logradouro, @Numero, @Complemento, @Bairro, @Observacao)
                """;
            var linhas = c.Enderecos.Select(e => new
            {
                idCorrentista,
                e.IdCategoria,
                e.IdUf,
                e.IdMunicipio,
                e.IdPais,
                Cep = e.Cep ?? "",
                Logradouro = e.Logradouro ?? "",
                Numero = e.Numero ?? "",
                Complemento = e.Complemento ?? "",
                Bairro = e.Bairro ?? "",
                Observacao = e.Observacao ?? "",
            }).ToList();
            await cnn.ExecuteAsync(new CommandDefinition(insEnd, linhas, tx, cancellationToken: ct));
        }

        if (c.Cnaes.Count > 0)
        {
            // cad_cnae: PK composta (idCNAE, idCorrentista) e idCNAE NÃO é auto-increment → gerar MAX+1 por linha.
            var ids = c.Cnaes.Where(id => id > 0).Distinct().ToList();
            if (ids.Count > 0)
            {
                int baseId = await cnn.ExecuteScalarAsync<int>(new CommandDefinition(
                    "SELECT COALESCE(MAX(idCNAE),0) FROM cad_cnae", transaction: tx, cancellationToken: ct));
                var cnaes = ids.Select((idCnae, i) => new { idCNAE = baseId + 1 + i, idCorrentista, idCategoria = idCnae }).ToList();
                await cnn.ExecuteAsync(new CommandDefinition(
                    "INSERT INTO cad_cnae (idCNAE, idCorrentista, idCategoria) VALUES (@idCNAE, @idCorrentista, @idCategoria)",
                    cnaes, tx, cancellationToken: ct));
            }
        }

        if (c.Contatos.Count > 0)
        {
            const string insCont = """
                INSERT INTO cad_contatos
                    (idCorrentista, idMeiosContato, NOME, CARGO, MEIOCONTATO, CNPJ_CPF, Observacao)
                VALUES
                    (@idCorrentista, @IdMeiosContato, @Nome, @Cargo, @MeioContato, @CnpjCpf, @Observacao)
                """;
            var linhas = c.Contatos.Select(ct2 => new
            {
                idCorrentista,
                ct2.IdMeiosContato,
                Nome = ct2.Nome ?? "",
                Cargo = ct2.Cargo ?? "",
                MeioContato = ct2.MeioContato ?? "",
                CnpjCpf = ct2.CnpjCpf ?? "",
                Observacao = ct2.Observacao ?? "",
            }).ToList();
            await cnn.ExecuteAsync(new CommandDefinition(insCont, linhas, tx, cancellationToken: ct));
        }
    }

    /// <summary>
    /// Grava os papéis (cliente/fornecedor) por existência: papel != null → INSERT (status ativo) ou
    /// UPDATE (preserva idStatus); papel == null → DELETE da linha. idCorrentista não é único, por isso
    /// não usamos upsert — assim o idCliente/idFornecedor é preservado no UPDATE.
    /// </summary>
    private static async Task GravarPapeisAsync(MySqlConnection cnn, System.Data.Common.DbTransaction tx,
        int idCorrentista, CorrentistaGravacao c, CancellationToken ct)
    {
        long agora = DateTimeOffset.Now.ToUnixTimeSeconds();

        // --- Cliente ---
        int? idCliente = await cnn.ExecuteScalarAsync<int?>(new CommandDefinition(
            "SELECT idCliente FROM cad_clientes WHERE idCorrentista = @idCorrentista LIMIT 1",
            new { idCorrentista }, tx, cancellationToken: ct));

        if (c.Cliente is { } cli)
        {
            var par = new DynamicParameters(new
            {
                idCorrentista,
                cli.IdVendedor,
                cli.IdTransportador,
                cli.IdFormaPagto,
                cli.IdFormulaPagto,
                cli.IdTabPreco,
                PrazoPagto = cli.PrazoPagto ?? "",
                Referencias = cli.Referencias ?? "",
                cli.LimiteCredito,
                cli.Desconto,
                CodSuframa = cli.CodSuframa ?? "",
                RoteiroEntrega = cli.RoteiroEntrega ?? "",
            });
            if (idCliente.HasValue)
            {
                par.Add("agora", agora);
                await cnn.ExecuteAsync(new CommandDefinition("""
                    UPDATE cad_clientes SET idVendedor=@IdVendedor, idTransportador=@IdTransportador,
                        idFormaPagto=@IdFormaPagto, idFormulaPagto=@IdFormulaPagto, idTabPreco=@IdTabPreco,
                        PrazoPagto=@PrazoPagto, Referencias=@Referencias, LimiteCredito=@LimiteCredito,
                        Desconto=@Desconto, CodSUFRAMA=@CodSuframa, RoteiroEntrega=@RoteiroEntrega, DataAtualizacao=@agora
                    WHERE idCorrentista=@idCorrentista
                    """, par, tx, cancellationToken: ct));
            }
            else
            {
                par.Add("agora", agora);
                par.Add("ativo", CorrentistaGravacao.StatusClienteAtivo);
                await cnn.ExecuteAsync(new CommandDefinition("""
                    INSERT INTO cad_clientes (idCorrentista, idStatus, idVendedor, idTransportador, idFormaPagto,
                        idFormulaPagto, idTabPreco, PrazoPagto, Referencias, LimiteCredito, Desconto, CodSUFRAMA,
                        RoteiroEntrega, DataCadastro)
                    VALUES (@idCorrentista, @ativo, @IdVendedor, @IdTransportador, @IdFormaPagto, @IdFormulaPagto,
                        @IdTabPreco, @PrazoPagto, @Referencias, @LimiteCredito, @Desconto, @CodSuframa, @RoteiroEntrega, @agora)
                    """, par, tx, cancellationToken: ct));
            }
        }
        else if (idCliente.HasValue)
        {
            await cnn.ExecuteAsync(new CommandDefinition(
                "DELETE FROM cad_clientes WHERE idCorrentista = @idCorrentista", new { idCorrentista }, tx, cancellationToken: ct));
        }

        // --- Fornecedor ---
        int? idFornecedor = await cnn.ExecuteScalarAsync<int?>(new CommandDefinition(
            "SELECT idFornecedor FROM cad_fornecedores WHERE idCorrentista = @idCorrentista LIMIT 1",
            new { idCorrentista }, tx, cancellationToken: ct));

        if (c.Fornecedor is { } forn)
        {
            var par = new DynamicParameters(new
            {
                idCorrentista,
                forn.IdComprador,
                forn.IdTransportador,
                forn.IdFormaPagto,
                forn.IdFormulaPagto,
                forn.IdTabPreco,
                PrazoPagto = forn.PrazoPagto ?? "",
                Referencias = forn.Referencias ?? "",
                forn.LimiteCredito,
                forn.Desconto,
            });
            if (idFornecedor.HasValue)
            {
                par.Add("agora", agora);
                await cnn.ExecuteAsync(new CommandDefinition("""
                    UPDATE cad_fornecedores SET idComprador=@IdComprador, idTransportador=@IdTransportador,
                        idFormaPagto=@IdFormaPagto, idFormulaPagto=@IdFormulaPagto, idTabPreco=@IdTabPreco,
                        PrazoPagto=@PrazoPagto, Referencias=@Referencias, LimiteCredito=@LimiteCredito,
                        Desconto=@Desconto, DataAtualizacao=@agora
                    WHERE idCorrentista=@idCorrentista
                    """, par, tx, cancellationToken: ct));
            }
            else
            {
                par.Add("agora", agora);
                par.Add("ativo", CorrentistaGravacao.StatusFornecedorAtivo);
                await cnn.ExecuteAsync(new CommandDefinition("""
                    INSERT INTO cad_fornecedores (idCorrentista, idStatus, idComprador, idTransportador, idFormaPagto,
                        idFormulaPagto, idTabPreco, PrazoPagto, Referencias, LimiteCredito, Desconto, DataCadastro)
                    VALUES (@idCorrentista, @ativo, @IdComprador, @IdTransportador, @IdFormaPagto, @IdFormulaPagto,
                        @IdTabPreco, @PrazoPagto, @Referencias, @LimiteCredito, @Desconto, @agora)
                    """, par, tx, cancellationToken: ct));
            }
        }
        else if (idFornecedor.HasValue)
        {
            await cnn.ExecuteAsync(new CommandDefinition(
                "DELETE FROM cad_fornecedores WHERE idCorrentista = @idCorrentista", new { idCorrentista }, tx, cancellationToken: ct));
        }

        // --- Vendedor ---
        int? idVendedor = await cnn.ExecuteScalarAsync<int?>(new CommandDefinition(
            "SELECT idVendedor FROM cad_vendedores WHERE idCorrentista = @idCorrentista LIMIT 1", new { idCorrentista }, tx, cancellationToken: ct));
        if (c.Vendedor is { } ven)
        {
            var par = new DynamicParameters(new
            {
                idCorrentista,
                Codigo = ven.Codigo ?? "",
                ven.IdCategoria,
                ven.IdComissao,
                ven.Comissao,
                ven.LimiteCredito,
                Observacao = ven.Observacao ?? "",
                agora,
            });
            if (idVendedor.HasValue)
                await cnn.ExecuteAsync(new CommandDefinition("""
                    UPDATE cad_vendedores SET Codigo=@Codigo, idCategoria=@IdCategoria, IDCOMISSAO=@IdComissao,
                        COMISSAO=@Comissao, LimiteCredito=@LimiteCredito, Observacao=@Observacao, DataAlteracao=@agora
                    WHERE idCorrentista=@idCorrentista
                    """, par, tx, cancellationToken: ct));
            else
            {
                par.Add("ativo", CorrentistaGravacao.StatusVendedorAtivo);
                await cnn.ExecuteAsync(new CommandDefinition("""
                    INSERT INTO cad_vendedores (idCorrentista, idStatus, idGUID, Codigo, idCategoria, IDCOMISSAO,
                        COMISSAO, LimiteCredito, Observacao, DataCadastro)
                    VALUES (@idCorrentista, @ativo, UUID(), @Codigo, @IdCategoria, @IdComissao, @Comissao,
                        @LimiteCredito, @Observacao, @agora)
                    """, par, tx, cancellationToken: ct));
            }
        }
        else if (idVendedor.HasValue)
            await cnn.ExecuteAsync(new CommandDefinition(
                "DELETE FROM cad_vendedores WHERE idCorrentista = @idCorrentista", new { idCorrentista }, tx, cancellationToken: ct));

        // --- Comprador ---
        int? idComprador = await cnn.ExecuteScalarAsync<int?>(new CommandDefinition(
            "SELECT idComprador FROM cad_compradores WHERE idCorrentista = @idCorrentista LIMIT 1", new { idCorrentista }, tx, cancellationToken: ct));
        if (c.Comprador is { } com)
        {
            var par = new DynamicParameters(new
            {
                idCorrentista,
                Codigo = com.Codigo ?? "",
                com.IdCategoria,
                com.IdFuncionario,
                Regiao = com.Regiao ?? "",
                com.IdComissao,
                com.Comissao,
                com.LimiteCredito,
                Observacao = com.Observacao ?? "",
                agora,
            });
            if (idComprador.HasValue)
                await cnn.ExecuteAsync(new CommandDefinition("""
                    UPDATE cad_compradores SET Codigo=@Codigo, idCategoria=@IdCategoria, idFuncionario=@IdFuncionario,
                        regiao=@Regiao, IDCOMISSAO=@IdComissao, COMISSAO=@Comissao, LimiteCredito=@LimiteCredito,
                        Observacao=@Observacao, DataAlteracao=@agora
                    WHERE idCorrentista=@idCorrentista
                    """, par, tx, cancellationToken: ct));
            else
            {
                par.Add("ativo", CorrentistaGravacao.StatusCompradorAtivo);
                await cnn.ExecuteAsync(new CommandDefinition("""
                    INSERT INTO cad_compradores (idCorrentista, idStatus, idGUID, Codigo, idCategoria, idFuncionario,
                        regiao, IDCOMISSAO, COMISSAO, LimiteCredito, Observacao, DataCadastro)
                    VALUES (@idCorrentista, @ativo, UUID(), @Codigo, @IdCategoria, @IdFuncionario, @Regiao,
                        @IdComissao, @Comissao, @LimiteCredito, @Observacao, @agora)
                    """, par, tx, cancellationToken: ct));
            }
        }
        else if (idComprador.HasValue)
            await cnn.ExecuteAsync(new CommandDefinition(
                "DELETE FROM cad_compradores WHERE idCorrentista = @idCorrentista", new { idCorrentista }, tx, cancellationToken: ct));

        // --- Transportador (mínimo) ---
        int? idTransp = await cnn.ExecuteScalarAsync<int?>(new CommandDefinition(
            "SELECT idTransportador FROM cad_transportadores WHERE idCorrentista = @idCorrentista LIMIT 1", new { idCorrentista }, tx, cancellationToken: ct));
        if (c.Transportador is { } tra)
        {
            var par = new { idCorrentista, tra.IdCategoria, Observacao = tra.Observacao ?? "", ativo = CorrentistaGravacao.StatusTransportadorAtivo };
            if (idTransp.HasValue)
                await cnn.ExecuteAsync(new CommandDefinition(
                    "UPDATE cad_transportadores SET idCategoria=@IdCategoria, Observacao=@Observacao WHERE idCorrentista=@idCorrentista",
                    par, tx, cancellationToken: ct));
            else
                await cnn.ExecuteAsync(new CommandDefinition(
                    "INSERT INTO cad_transportadores (idCorrentista, idStatus, idCategoria, Observacao) VALUES (@idCorrentista, @ativo, @IdCategoria, @Observacao)",
                    par, tx, cancellationToken: ct));
        }
        else if (idTransp.HasValue)
            await cnn.ExecuteAsync(new CommandDefinition(
                "DELETE FROM cad_transportadores WHERE idCorrentista = @idCorrentista", new { idCorrentista }, tx, cancellationToken: ct));

        // --- Funcionário (entidade própria, endereço inline) ---
        int? idFunc = await cnn.ExecuteScalarAsync<int?>(new CommandDefinition(
            "SELECT idFuncionario FROM cad_funcionarios WHERE idCorrentista = @idCorrentista LIMIT 1", new { idCorrentista }, tx, cancellationToken: ct));
        if (c.Funcionario is { } fun)
        {
            var par = new DynamicParameters(new
            {
                idCorrentista,
                fun.IdCategoria,
                fun.IdUf,
                Codigo = fun.Codigo ?? "",
                NomeFantasia = fun.NomeFantasia ?? "",
                RazaoSocial = fun.RazaoSocial ?? "",
                Cpf = fun.Cpf ?? "",
                Rg = fun.Rg ?? "",
                Cep = fun.Cep ?? "",
                Logradouro = fun.Logradouro ?? "",
                Numero = fun.Numero ?? "",
                Complemento = fun.Complemento ?? "",
                Bairro = fun.Bairro ?? "",
                Municipio = fun.Municipio ?? "",
                Observacao = fun.Observacao ?? "",
                Referencias = fun.Referencias ?? "",
                agora,
            });
            if (idFunc.HasValue)
                await cnn.ExecuteAsync(new CommandDefinition("""
                    UPDATE cad_funcionarios SET idCategoria=@IdCategoria, idUF=@IdUf, Codigo=NULLIF(@Codigo,''), NomeFantasia=@NomeFantasia,
                        RazaoSocial=@RazaoSocial, CPF=@Cpf, RG=@Rg, CEP=@Cep, Logradouro=@Logradouro, Numero=@Numero,
                        Complemento=@Complemento, Bairro=@Bairro, Municipio=@Municipio, Observacao=@Observacao,
                        Referencias=@Referencias, DataAtualizacao=@agora
                    WHERE idCorrentista=@idCorrentista
                    """, par, tx, cancellationToken: ct));
            else
            {
                par.Add("ativo", CorrentistaGravacao.StatusFuncionarioAtivo);
                await cnn.ExecuteAsync(new CommandDefinition("""
                    INSERT INTO cad_funcionarios (idCorrentista, idStatus, idGUID, idCategoria, idUF, Codigo, NomeFantasia,
                        RazaoSocial, CPF, RG, CEP, Logradouro, Numero, Complemento, Bairro, Municipio, Observacao, Referencias, DataCadastro)
                    VALUES (@idCorrentista, @ativo, UUID(), @IdCategoria, @IdUf, NULLIF(@Codigo,''), @NomeFantasia, @RazaoSocial, @Cpf,
                        @Rg, @Cep, @Logradouro, @Numero, @Complemento, @Bairro, @Municipio, @Observacao, @Referencias, @agora)
                    """, par, tx, cancellationToken: ct));
            }
        }
        else if (idFunc.HasValue)
            await cnn.ExecuteAsync(new CommandDefinition(
                "DELETE FROM cad_funcionarios WHERE idCorrentista = @idCorrentista", new { idCorrentista }, tx, cancellationToken: ct));

        // --- Meeiro (mínimo — fornecedor de MP dos lotes) ---
        int? idMeeiro = await cnn.ExecuteScalarAsync<int?>(new CommandDefinition(
            "SELECT idMeeiro FROM cad_meeiros WHERE idCorrentista = @idCorrentista LIMIT 1", new { idCorrentista }, tx, cancellationToken: ct));
        if (c.Meeiro is { } mee)
        {
            var par = new { idCorrentista, mee.IdCategoria, Observacao = mee.Observacao ?? "", ativo = CorrentistaGravacao.StatusMeeiroAtivo };
            if (idMeeiro.HasValue)
                await cnn.ExecuteAsync(new CommandDefinition(
                    "UPDATE cad_meeiros SET idCategoria=@IdCategoria, Observacao=@Observacao WHERE idCorrentista=@idCorrentista",
                    par, tx, cancellationToken: ct));
            else
                await cnn.ExecuteAsync(new CommandDefinition(
                    "INSERT INTO cad_meeiros (idCorrentista, idStatus, idCategoria, idEndereco, Observacao) VALUES (@idCorrentista, @ativo, @IdCategoria, 0, @Observacao)",
                    par, tx, cancellationToken: ct));
        }
        else if (idMeeiro.HasValue)
            await cnn.ExecuteAsync(new CommandDefinition(
                "DELETE FROM cad_meeiros WHERE idCorrentista = @idCorrentista", new { idCorrentista }, tx, cancellationToken: ct));
    }
}
