using System.Text;

namespace SGe.Net.Domain.Nfe;

/// <summary>
/// Gera a chave de acesso da NF-e (44 dígitos), conforme o layout SEFAZ:
/// cUF(2) + AAMM(4) + CNPJ(14) + mod(2) + série(3) + nNF(9) + tpEmis(1) + cNF(8) + cDV(1).
/// Validada contra chaves reais (ex.: 35110707723812000104550010000015151690477379).
/// </summary>
public static class ChaveAcesso
{
    /// <summary>Monta os 44 dígitos (43 + dígito verificador módulo 11).</summary>
    public static string Gerar(int cUf, DateTime dataEmissao, string cnpj, int modelo, int serie,
        int numero, int tpEmis, int cNF)
    {
        string sb = new StringBuilder()
            .Append(cUf.ToString("D2"))
            .Append(dataEmissao.ToString("yyMM"))
            .Append(SomenteDigitos(cnpj).PadLeft(14, '0'))
            .Append(modelo.ToString("D2"))
            .Append(serie.ToString("D3"))
            .Append(numero.ToString("D9"))
            .Append(tpEmis.ToString("D1"))
            .Append((cNF % 100_000_000).ToString("D8"))
            .ToString();
        return sb + DigitoVerificador(sb);
    }

    /// <summary>Dígito verificador (módulo 11, pesos 2..9 da direita p/ esquerda) dos 43 dígitos.</summary>
    public static char DigitoVerificador(string chave43)
    {
        int soma = 0, peso = 2;
        for (int i = chave43.Length - 1; i >= 0; i--)
        {
            soma += (chave43[i] - '0') * peso;
            peso = peso == 9 ? 2 : peso + 1;
        }
        int resto = soma % 11;
        int dv = 11 - resto;
        return (dv >= 10 ? 0 : dv).ToString()[0];
    }

    private static string SomenteDigitos(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder(s.Length);
        foreach (char c in s) if (char.IsDigit(c)) sb.Append(c);
        return sb.ToString();
    }
}
