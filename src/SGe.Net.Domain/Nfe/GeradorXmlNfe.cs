using System.Globalization;
using System.Xml.Linq;
using SGe.Net.Domain.Empresas;

namespace SGe.Net.Domain.Nfe;

/// <summary>
/// Monta o XML da NF-e (layout 4.00) a partir da nota + emitente. Subconjunto representativo e
/// bem-formado (ide/emit/dest/det/total/transp/pag/infAdic) — a validação contra o XSD oficial e a
/// assinatura ficam para o provider real (OpenAC.Net.NFe). Não assina nem transmite.
/// </summary>
public static class GeradorXmlNfe
{
    private static readonly XNamespace Ns = "http://www.portalfiscal.inf.br/nfe";
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string Gerar(Emitente emit, NotaNfe nota, string chave, int ambiente)
    {
        string chave43 = chave.Length >= 44 ? chave[..43] : chave;
        string cNF = chave43.Length >= 43 ? chave43.Substring(35, 8) : "00000000";
        char cDV = chave.Length == 44 ? chave[43] : ChaveAcesso.DigitoVerificador(chave43);
        DateTime emi = DateTimeOffset.FromUnixTimeSeconds(nota.DataEmissao > 0 ? nota.DataEmissao
            : DateTimeOffset.Now.ToUnixTimeSeconds()).LocalDateTime;

        var ide = new XElement(Ns + "ide",
            E("cUF", emit.CodUf.ToString("D2")), E("cNF", cNF), E("natOp", nota.NaturezaOp),
            E("mod", nota.Modelo), E("serie", nota.Serie), E("nNF", nota.Numero.ToString()),
            E("dhEmi", emi.ToString("yyyy-MM-ddTHH:mm:sszzz")), E("tpNF", "1"), E("idDest", IdDestino(emit.Uf, nota.DestUf)),
            E("cMunFG", emit.CodMunicipio.ToString()), E("tpImp", "1"), E("tpEmis", "1"), E("cDV", cDV.ToString()),
            E("tpAmb", ambiente.ToString()), E("finNFe", "1"), E("indFinal", "1"), E("indPres", "1"),
            E("procEmi", "0"), E("verProc", "SGe.Net"));

        var emitEl = new XElement(Ns + "emit",
            E("CNPJ", Dig(emit.Cnpj)), E("xNome", emit.RazaoSocial), E("xFant", emit.Fantasia),
            new XElement(Ns + "enderEmit",
                E("xLgr", Ou(emit.Logradouro, "SEM LOGRADOURO")), E("nro", Ou(emit.Numero, "S/N")),
                E("xBairro", Ou(emit.Bairro, "CENTRO")), E("cMun", emit.CodMunicipio.ToString()),
                E("xMun", Ou(emit.Municipio, "")), E("UF", emit.Uf), E("CEP", Dig(emit.Cep)),
                E("cPais", "1058"), E("xPais", "BRASIL"), EOpc("fone", Dig(emit.Telefone))),
            E("IE", Dig(emit.Ie)), E("CRT", emit.Crt.ToString()));

        var dest = MontarDest(nota);

        var dets = nota.Itens.Select(it => MontarDet(it, emit.Crt));

        var total = new XElement(Ns + "total", new XElement(Ns + "ICMSTot",
            E("vBC", M(nota.IcmsBase)), E("vICMS", M(nota.IcmsValor)), E("vICMSDeson", "0.00"),
            E("vFCP", "0.00"), E("vBCST", "0.00"), E("vST", M(nota.IcmsValorSt)), E("vFCPST", "0.00"),
            E("vFCPSTRet", "0.00"), E("vProd", M(nota.TotalProduto)), E("vFrete", M(nota.Frete)),
            E("vSeg", M(nota.Seguro)), E("vDesc", M(nota.Desconto)), E("vII", "0.00"), E("vIPI", M(nota.IpiValor)),
            E("vIPIDevol", "0.00"), E("vPIS", M(nota.Pis)), E("vCOFINS", M(nota.Cofins)),
            E("vOutro", M(nota.Despesas)), E("vNF", M(nota.TotalNota))));

        var transp = new XElement(Ns + "transp", E("modFrete", "9"));
        var pag = new XElement(Ns + "pag", new XElement(Ns + "detPag",
            E("tPag", "90"), E("vPag", M(nota.TotalNota))));

        var infNFe = new XElement(Ns + "infNFe",
            new XAttribute("versao", "4.00"), new XAttribute("Id", "NFe" + chave),
            ide, emitEl, dest, dets, total, transp, pag);

        var doc = new XDocument(new XDeclaration("1.0", "UTF-8", null),
            new XElement(Ns + "NFe", infNFe));
        return doc.Declaration + Environment.NewLine + doc.Root!.ToString();
    }

    private static XElement MontarDest(NotaNfe nota)
    {
        string doc = Dig(nota.DestCnpjCpf);
        var dest = new XElement(Ns + "dest",
            doc.Length > 11 ? E("CNPJ", doc) : E("CPF", doc.PadLeft(11, '0')),
            E("xNome", Ou(nota.DestNome, "CONSUMIDOR")),
            new XElement(Ns + "enderDest",
                E("xLgr", Ou(nota.DestLogradouro, "SEM LOGRADOURO")), E("nro", Ou(nota.DestNumero, "S/N")),
                E("xBairro", Ou(nota.DestBairro, "CENTRO")),
                E("cMun", (nota.DestCodMunicipio > 0 ? nota.DestCodMunicipio : 9999999).ToString()),
                E("xMun", Ou(nota.DestMunicipio, "")), E("UF", Ou(nota.DestUf, "EX")), E("CEP", Dig(nota.DestCep)),
                E("cPais", "1058"), E("xPais", "BRASIL"), EOpc("fone", Dig(nota.DestTelefone))));
        if (!string.IsNullOrWhiteSpace(nota.DestIe))
            dest.Add(E("indIEDest", "1"), E("IE", Dig(nota.DestIe)));
        else
            dest.Add(E("indIEDest", "9"));
        return dest;
    }

    private static XElement MontarDet(NotaNfeItem it, int crt)
    {
        var prod = new XElement(Ns + "prod",
            E("cProd", Ou(it.Codigo, it.Numero.ToString())), E("cEAN", "SEM GTIN"), E("xProd", Ou(it.Descricao, "ITEM")),
            E("NCM", Ou(Dig(it.Ncm), "00000000")), E("CFOP", Ou(it.Cfop, "5102")), E("uCom", Ou(it.Unidade, "UN")),
            E("qCom", Q(it.Quantidade)), E("vUnCom", Q(it.PrecoUnitario)), E("vProd", M(it.TotalProduto)),
            E("cEANTrib", "SEM GTIN"), E("uTrib", Ou(it.Unidade, "UN")), E("qTrib", Q(it.Quantidade)),
            E("vUnTrib", Q(it.PrecoUnitario)), E("indTot", "1"));

        var icms = new XElement(Ns + "ICMS", crt == 1 || crt == 2
            ? new XElement(Ns + "ICMSSN102", E("orig", "0"), E("CSOSN", Ou(it.Csosn, "102")))
            : new XElement(Ns + "ICMS00", E("orig", "0"), E("CST", Ou(it.Cst, "00")), E("modBC", "3"),
                E("vBC", M(it.IcmsBase)), E("pICMS", M(it.IcmsAliquota)), E("vICMS", M(it.IcmsValor))));

        var pis = it.PisValor > 0
            ? new XElement(Ns + "PIS", new XElement(Ns + "PISAliq", E("CST", "01"), E("vBC", M(it.PisBase)),
                E("pPIS", M(it.PisAliquota)), E("vPIS", M(it.PisValor))))
            : new XElement(Ns + "PIS", new XElement(Ns + "PISNT", E("CST", "07")));
        var cofins = it.CofinsValor > 0
            ? new XElement(Ns + "COFINS", new XElement(Ns + "COFINSAliq", E("CST", "01"), E("vBC", M(it.CofinsBase)),
                E("pCOFINS", M(it.CofinsAliquota)), E("vCOFINS", M(it.CofinsValor))))
            : new XElement(Ns + "COFINS", new XElement(Ns + "COFINSNT", E("CST", "07")));

        return new XElement(Ns + "det", new XAttribute("nItem", it.Numero),
            prod, new XElement(Ns + "imposto", icms, pis, cofins));
    }

    private static string IdDestino(string ufEmit, string ufDest) =>
        string.IsNullOrWhiteSpace(ufDest) || string.Equals(ufEmit, ufDest, StringComparison.OrdinalIgnoreCase) ? "1" : "2";

    private static XElement E(string nome, string? valor) => new(Ns + nome, valor ?? "");
    private static XElement? EOpc(string nome, string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : new XElement(Ns + nome, valor);
    private static string M(decimal v) => v.ToString("F2", Inv);
    private static string Q(decimal v) => v.ToString("F4", Inv);
    private static string Ou(string? v, string padrao) => string.IsNullOrWhiteSpace(v) ? padrao : v.Trim();

    private static string Dig(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return new string(s.Where(char.IsDigit).ToArray());
    }
}
