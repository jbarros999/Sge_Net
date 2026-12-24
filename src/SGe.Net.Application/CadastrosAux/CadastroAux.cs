using SGe.Net.Domain.Common;

namespace SGe.Net.Application.CadastrosAux;

/// <summary>Coluna whitelistada de um cadastro auxiliar: nome no banco × propriedade JSON.</summary>
public sealed record CadastroAuxColuna(string Coluna, string Prop, bool Editavel = true);

/// <summary>
/// Metadado de um cadastro auxiliar genérico (config por tabela). Só nomes desta whitelist entram
/// no SQL — valores são sempre parametrizados. PK é sempre projetada como "id".
/// </summary>
public sealed record CadastroAuxMeta(
    string Slug,
    string Tabela,
    string Pk,
    IReadOnlyList<CadastroAuxColuna> Colunas,
    IReadOnlyList<string> BuscaColunas,
    string OrdemColuna,
    bool TemGuid = false,
    bool TemDataCriacao = false);

/// <summary>Registro central dos cadastros auxiliares genéricos (espelha o CADASTROS do front).</summary>
public static class CadastrosAuxRegistry
{
    public static readonly IReadOnlyDictionary<string, CadastroAuxMeta> Todos =
        new Dictionary<string, CadastroAuxMeta>(StringComparer.OrdinalIgnoreCase)
        {
            ["formas-pagamento"] = new("formas-pagamento", "tab_formapagto", "idFormaPagto",
                [new("Codigo", "codigo"), new("Sigla", "sigla"), new("Descricao", "descricao"), new("Parcelas", "parcelas")],
                ["Codigo", "Descricao", "Sigla"], "Descricao", TemGuid: true),

            ["formulas-pagamento"] = new("formulas-pagamento", "tab_formulapagto", "idFormulaPagto",
                [new("Codigo", "codigo"), new("Descricao", "descricao"), new("Observacao", "observacao"), new("Acrescimo", "acrescimo")],
                ["Codigo", "Descricao"], "Descricao", TemGuid: true),

            ["bancos"] = new("bancos", "tab_bancos", "idBanco",
                [new("Codigo", "codigo"), new("Descricao", "descricao")],
                ["Codigo", "Descricao"], "Descricao"),

            ["ufs"] = new("ufs", "cad_uf", "idUF",
                [new("Sigla", "sigla"), new("Descricao", "descricao"), new("Regiao", "regiao"),
                 new("ICMSAliquota", "icmsAliquota"), new("Observacao", "observacao")],
                ["Sigla", "Descricao"], "Sigla"),

            ["meios-contato"] = new("meios-contato", "cad_meioscontato", "idMeiosContato",
                [new("CODIGO", "codigo"), new("DESCRICAO", "descricao")],
                ["CODIGO", "DESCRICAO"], "DESCRICAO"),

            ["incisos"] = new("incisos", "cad_inciso", "IdInciso",
                [new("Codigo", "codigo"), new("Descricao", "descricao")],
                ["Codigo", "Descricao"], "Codigo"),

            ["ncm"] = new("ncm", "tab_ncm", "idNCM",
                [new("Codigo", "codigo"), new("Descricao", "descricao"), new("Aliquota", "aliquota"), new("Observacao", "observacao")],
                ["Codigo", "Descricao"], "Codigo"),

            ["comissoes"] = new("comissoes", "cad_comissoes", "idComissao",
                [new("Codigo", "codigo"), new("Descricao", "descricao"), new("MargemMin", "margemMin"),
                 new("MargemMax", "margemMax"), new("Comissao", "comissao")],
                ["Codigo", "Descricao"], "Descricao", TemGuid: true),

            ["sittrib-pis"] = new("sittrib-pis", "tab_pis_sittrib", "idSitTribPIS",
                [new("Codigo", "codigo"), new("Descricao", "descricao"), new("VALORPIS", "valor")],
                ["Codigo", "Descricao"], "Codigo"),

            ["sittrib-cofins"] = new("sittrib-cofins", "tab_cofins_sittrib", "idSitTribCOFINS",
                [new("Codigo", "codigo"), new("Descricao", "descricao"), new("VALORCOFINS", "valor")],
                ["Codigo", "Descricao"], "Codigo"),

            ["sittrib-ipi"] = new("sittrib-ipi", "tab_ipi_sittrib", "idSitTribIPI",
                [new("Codigo", "codigo"), new("Descricao", "descricao"), new("VALORIPI", "valor")],
                ["Codigo", "Descricao"], "Codigo"),

            ["cnae"] = new("cnae", "tab_cnae", "idCNAE",
                [new("Codigo", "codigo"), new("Descricao", "descricao"), new("Observacao", "observacao")],
                ["Codigo", "Descricao"], "Codigo"),

            ["areas-atividade"] = new("areas-atividade", "cad_areaatividade", "idArea",
                [new("Codigo", "codigo"), new("Descricao", "descricao")],
                ["Codigo", "Descricao"], "Descricao"),

            // Grupo de Atividade (cad_grupoatividade) — legado frmGrupoAtividades; o dono confirmou que ainda usa.
            ["grupos-atividade"] = new("grupos-atividade", "cad_grupoatividade", "idGrupoAtividade",
                [new("Codigo", "codigo"), new("Descricao", "descricao")],
                ["Codigo", "Descricao"], "Descricao"),

            ["documentos-fiscais"] = new("documentos-fiscais", "tab_tipodocto", "idTipoDocto",
                [new("Codigo", "codigo"), new("Descricao", "descricao"), new("DataCompetencia", "competencia"),
                 new("ValorOriginal", "valorOriginal"), new("ValorRecolhimento", "valorRecolhimento"), new("Observacao", "observacao")],
                ["Codigo", "Descricao"], "Descricao"),

            // Contábil (Fase 6): plano de contas + transações. idNatureza 1=Sintética/2=Analítica.
            ["plano-contas"] = new("plano-contas", "cad_contas", "idConta",
                [new("Codigo", "codigo"), new("Descricao", "descricao"), new("idNatureza", "idNatureza"),
                 new("idCategoria", "idCategoria"), new("idStatus", "idStatus"), new("SaldoInicial", "saldoInicial")],
                ["Codigo", "Descricao"], "Codigo", TemGuid: true, TemDataCriacao: true),

            ["transacoes-contabeis"] = new("transacoes-contabeis", "cad_transcontabil", "idTransContabil",
                [new("Codigo", "codigo"), new("Descricao", "descricao"), new("idContaDeb", "idContaDeb"),
                 new("idContaCred", "idContaCred"), new("Saida", "saida"), new("Entrada", "entrada"), new("idStatus", "idStatus")],
                ["Codigo", "Descricao"], "Codigo"),
        };

    public static CadastroAuxMeta? Resolver(string slug) =>
        Todos.TryGetValue(slug, out var m) ? m : null;
}

/// <summary>Filtro genérico (busca + sort + paginação) p/ cadastro auxiliar.</summary>
public sealed record CadastroAuxFiltro(string? Termo, string? OrdenarPor, bool Descendente, int Pagina, int Tamanho);

public interface ICadastroAuxRepository
{
    Task<PagedResult<Dictionary<string, object?>>> ListarAsync(CadastroAuxMeta meta, CadastroAuxFiltro filtro, CancellationToken ct = default);
    Task<Dictionary<string, object?>?> ObterAsync(CadastroAuxMeta meta, long id, CancellationToken ct = default);
    Task<long> CriarAsync(CadastroAuxMeta meta, IReadOnlyDictionary<string, object?> valores, CancellationToken ct = default);
    Task<bool> AtualizarAsync(CadastroAuxMeta meta, long id, IReadOnlyDictionary<string, object?> valores, CancellationToken ct = default);
    Task<IReadOnlyList<string>> ValidarAsync(CadastroAuxMeta meta, long? id, IReadOnlyDictionary<string, object?> valores, CancellationToken ct = default);
}
