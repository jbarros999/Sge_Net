using System.Net;
using System.Text.Json;
using SGe.Net.Domain.Integracoes;

namespace SGe.Net.Infrastructure.Integracoes;

/// <summary>
/// Consulta de CNPJ com FALLBACK entre provedores públicos gratuitos da Receita Federal:
/// 1º <c>BrasilAPI</c> (brasilapi.com.br); se 429/erro transitório, cai para 2º <c>ReceitaWS</c>
/// (receitaws.com.br). Cada um tem rate-limit próprio por IP — encadear reduz muito o "Too Many Requests".
/// HttpClient único (singleton) para evitar exaustão de sockets.
/// </summary>
public sealed class BrasilApiCnpjService(HttpClient http) : IConsultaCnpjService
{
    public async Task<DadosCnpj?> ConsultarAsync(string cnpj, CancellationToken ct = default)
    {
        string digitos = new string((cnpj ?? "").Where(char.IsDigit).ToArray());
        if (digitos.Length != 14)
            throw new ArgumentException("O CNPJ deve ter 14 dígitos.");

        try
        {
            return await ViaBrasilApiAsync(digitos, ct);
        }
        catch (HttpRequestException ex) when (EhTransitorio(ex))
        {
            // BrasilAPI indisponível/limitada → tenta o provedor alternativo. Se este também falhar,
            // a exceção sobe e o controller traduz (429/502/504).
            return await ViaReceitaWsAsync(digitos, ct, erroAnterior: ex);
        }
    }

    /// <summary>Erro que justifica tentar o outro provedor: rate-limit (429), 5xx ou falha de conexão.</summary>
    private static bool EhTransitorio(HttpRequestException ex) =>
        ex.StatusCode is null
        || ex.StatusCode == HttpStatusCode.TooManyRequests
        || (int)ex.StatusCode >= 500;

    // ---- Provedor 1: BrasilAPI ----
    private async Task<DadosCnpj?> ViaBrasilApiAsync(string digitos, CancellationToken ct)
    {
        using HttpResponseMessage resp = await http.GetAsync($"https://brasilapi.com.br/api/cnpj/v1/{digitos}", ct);
        if (resp.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
            return null;
        resp.EnsureSuccessStatusCode();

        await using Stream stream = await resp.Content.ReadAsStreamAsync(ct);
        using JsonDocument doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        JsonElement r = doc.RootElement;
        string T(string p) => Texto(r, p);

        return new DadosCnpj
        {
            Cnpj = FormatarCnpj(digitos),
            RazaoSocial = T("razao_social"),
            NomeFantasia = T("nome_fantasia"),
            SituacaoCadastral = T("descricao_situacao_cadastral"),
            Logradouro = T("logradouro"),
            Numero = T("numero"),
            Complemento = T("complemento"),
            Bairro = T("bairro"),
            Municipio = T("municipio"),
            Uf = T("uf"),
            Cep = FormatarCep(T("cep")),
            Telefone = T("ddd_telefone_1"),
            Email = T("email"),
            CnaeCodigo = T("cnae_fiscal"),
            CnaeDescricao = T("cnae_fiscal_descricao"),
            NaturezaJuridicaCodigo = T("codigo_natureza_juridica"),
            NaturezaJuridica = T("natureza_juridica"),
            Porte = T("porte"),
        };
    }

    // ---- Provedor 2 (fallback): ReceitaWS ----
    private async Task<DadosCnpj?> ViaReceitaWsAsync(string digitos, CancellationToken ct, HttpRequestException erroAnterior)
    {
        HttpResponseMessage resp;
        try
        {
            resp = await http.GetAsync($"https://receitaws.com.br/v1/cnpj/{digitos}", ct);
        }
        catch (HttpRequestException)
        {
            throw erroAnterior; // os dois falharam → propaga o erro original (BrasilAPI) p/ o controller traduzir
        }

        using (resp)
        {
            if (resp.StatusCode == HttpStatusCode.NotFound) return null;
            if (!resp.IsSuccessStatusCode) throw erroAnterior; // inclui 429 do ReceitaWS → mantém msg amigável

            await using Stream stream = await resp.Content.ReadAsStreamAsync(ct);
            using JsonDocument doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            JsonElement r = doc.RootElement;
            string T(string p) => Texto(r, p);

            // ReceitaWS responde 200 com status:"ERROR" para CNPJ inexistente/limite.
            if (string.Equals(T("status"), "ERROR", StringComparison.OrdinalIgnoreCase))
            {
                string msg = T("message");
                if (msg.Contains("excedido", StringComparison.OrdinalIgnoreCase)
                    || msg.Contains("Too many", StringComparison.OrdinalIgnoreCase))
                    throw erroAnterior;
                return null; // "CNPJ inválido" / "não encontrado"
            }

            (string cnae, string cnaeDesc) = AtividadePrincipalReceitaWs(r);
            (string natCod, string natDesc) = SepararCodigo(T("natureza_juridica"));

            return new DadosCnpj
            {
                Cnpj = FormatarCnpj(digitos),
                RazaoSocial = T("nome"),
                NomeFantasia = T("fantasia"),
                SituacaoCadastral = T("situacao"),
                Logradouro = T("logradouro"),
                Numero = T("numero"),
                Complemento = T("complemento"),
                Bairro = T("bairro"),
                Municipio = T("municipio"),
                Uf = T("uf"),
                Cep = FormatarCep(T("cep")),
                Telefone = T("telefone"),
                Email = T("email"),
                CnaeCodigo = cnae,
                CnaeDescricao = cnaeDesc,
                NaturezaJuridicaCodigo = natCod,
                NaturezaJuridica = natDesc,
                Porte = T("porte"),
            };
        }
    }

    private static (string Codigo, string Descricao) AtividadePrincipalReceitaWs(JsonElement r)
    {
        if (r.TryGetProperty("atividade_principal", out JsonElement at)
            && at.ValueKind == JsonValueKind.Array && at.GetArrayLength() > 0)
        {
            JsonElement p = at[0];
            return (Texto(p, "code"), Texto(p, "text"));
        }
        return ("", "");
    }

    /// <summary>"399-9 - Associação Privada" → ("399-9", "399-9 - Associação Privada"). Sem " - " devolve a string toda.</summary>
    private static (string Codigo, string Descricao) SepararCodigo(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return ("", "");
        int i = valor.IndexOf(" - ", StringComparison.Ordinal);
        return i > 0 ? (valor[..i].Trim(), valor) : ("", valor);
    }

    private static string Texto(JsonElement obj, string prop)
    {
        if (!obj.TryGetProperty(prop, out JsonElement v)) return "";
        return v.ValueKind switch
        {
            JsonValueKind.String => v.GetString() ?? "",
            JsonValueKind.Number => v.ToString(),
            _ => "",
        };
    }

    private static string FormatarCnpj(string d) =>
        $"{d[..2]}.{d[2..5]}.{d[5..8]}/{d[8..12]}-{d[12..]}";

    private static string FormatarCep(string cep)
    {
        string d = new string(cep.Where(char.IsDigit).ToArray());
        return d.Length == 8 ? $"{d[..5]}-{d[5..]}" : cep;
    }
}
