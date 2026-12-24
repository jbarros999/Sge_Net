using System.Globalization;
using DFe.Classes.Entidades;
using DFe.Classes.Flags;
using NFe.Classes;
using NFe.Classes.Informacoes;
using NFe.Classes.Informacoes.Destinatario;
using NFe.Classes.Informacoes.Detalhe;
using NFe.Classes.Informacoes.Detalhe.Tributacao;
using NFe.Classes.Informacoes.Detalhe.Tributacao.Estadual;
using NFe.Classes.Informacoes.Detalhe.Tributacao.Estadual.Tipos;
using NFe.Classes.Informacoes.Detalhe.Tributacao.Federal;
using NFe.Classes.Informacoes.Detalhe.Tributacao.Federal.Tipos;
using NFe.Classes.Informacoes.Emitente;
using NFe.Classes.Informacoes.Identificacao;
using NFe.Classes.Informacoes.Identificacao.Tipos;
using NFe.Classes.Informacoes.Pagamento;
using NFe.Classes.Informacoes.Total;
using NFe.Classes.Informacoes.Transporte;
using NFe.Utils;
using NFe.Utils.NFe;
using SGe.Net.Domain.Empresas;
using SGe.Net.Domain.Nfe;

namespace SGe.Net.Infrastructure.Nfe;

/// <summary>
/// Constrói o objeto <see cref="NFe.Classes.NFe"/> do Zeus.Net.NFe (leiaute oficial 4.00) a partir do
/// nosso <see cref="NotaNfe"/> + <see cref="Emitente"/>, e serializa para XML via <c>ObterXmlString</c>.
/// Mapeamento fiscal representativo (Simples→CSOSN; Normal→ICMS00; PIS/COFINS por alíquota) — refino
/// fino de CST/CSOSN por situação tributária fica para a entrada em produção.
/// </summary>
public static class ZeusNfeBuilder
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>Monta o objeto NFe do Zeus a partir da nota + emitente + chave.</summary>
    public static NFe.Classes.NFe Construir(Emitente emit, NotaNfe nota, string chave, int ambiente)
    {
        string chave44 = chave.Length == 44 ? chave : chave.PadRight(44, '0');
        string cNF = chave44.Substring(35, 8);
        int cDV = chave44[43] - '0';
        Estado ufEmit = ParseEstado(emit.Uf);
        DateTimeOffset emissao = nota.DataEmissao > 0
            ? DateTimeOffset.FromUnixTimeSeconds(nota.DataEmissao).ToLocalTime()
            : DateTimeOffset.Now;

        var ide = new ide
        {
            cUF = ufEmit,
            cNF = cNF,
            natOp = Cortar(Ou(nota.NaturezaOp, "VENDA"), 60),
            mod = ModeloDocumento.NFe,
            serie = int.TryParse(nota.Serie, out var s) ? s : 1,
            nNF = nota.Numero,
            dhEmi = emissao,
            tpNF = TipoNFe.tnSaida,
            idDest = string.Equals(emit.Uf, nota.DestUf, StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(nota.DestUf)
                ? DestinoOperacao.doInterna : DestinoOperacao.doInterestadual,
            cMunFG = emit.CodMunicipio,
            tpImp = TipoImpressao.tiRetrato,
            tpEmis = TipoEmissao.teNormal,
            cDV = cDV,
            tpAmb = ambiente == 1 ? TipoAmbiente.Producao : TipoAmbiente.Homologacao,
            finNFe = FinalidadeNFe.fnNormal,
            indFinal = ConsumidorFinal.cfConsumidorFinal,
            indPres = PresencaComprador.pcPresencial,
            procEmi = ProcessoEmissao.peAplicativoContribuinte,
            verProc = "SGe.Net",
        };

        var emitEl = new emit
        {
            CNPJ = Dig(emit.Cnpj),
            xNome = Cortar(emit.RazaoSocial, 60),
            xFant = Cortar(emit.Fantasia, 60),
            enderEmit = new enderEmit
            {
                xLgr = Cortar(Ou(emit.Logradouro, "SEM LOGRADOURO"), 60),
                nro = Ou(emit.Numero, "S/N"),
                xBairro = Cortar(Ou(emit.Bairro, "CENTRO"), 60),
                cMun = emit.CodMunicipio,
                xMun = Cortar(Ou(emit.Municipio, "NAO INFORMADO"), 60),
                UF = ufEmit,
                CEP = Dig(emit.Cep),
                cPais = 1058,
                xPais = "BRASIL",
                fone = Fone(emit.Telefone),
            },
            IE = Dig(emit.Ie),
            CRT = ParseCrt(emit.Crt),
        };

        var dest = MontarDest(nota);
        var dets = nota.Itens.Select(it => MontarDet(it, emit.Crt)).ToList();

        var total = new total
        {
            ICMSTot = new ICMSTot
            {
                vBC = nota.IcmsBase,
                vICMS = nota.IcmsValor,
                vBCST = 0,
                vST = nota.IcmsValorSt,
                vProd = nota.TotalProduto,
                vFrete = nota.Frete,
                vSeg = nota.Seguro,
                vDesc = nota.Desconto,
                vII = 0,
                vIPI = nota.IpiValor,
                vPIS = nota.Pis,
                vCOFINS = nota.Cofins,
                vOutro = nota.Despesas,
                vNF = nota.TotalNota,
            },
        };

        var transp = new transp { modFrete = ModalidadeFrete.mfSemFrete };
        var pag = new pag { detPag = [new detPag { tPag = FormaPagamento.fpOutro, vPag = nota.TotalNota }] };

        return new NFe.Classes.NFe
        {
            infNFe = new infNFe
            {
                versao = "4.00",
                Id = "NFe" + chave44,
                ide = ide,
                emit = emitEl,
                dest = dest,
                det = dets,
                total = total,
                transp = transp,
                pag = [pag],
            },
        };
    }

    /// <summary>Configura a instância do Zeus (versão/ambiente) e serializa a NFe em XML (leiaute oficial).</summary>
    public static string GerarXml(Emitente emit, NotaNfe nota, string chave, int ambiente)
    {
        ConfigurarInstancia(ambiente, ParseEstado(emit.Uf));
        return Construir(emit, nota, chave, ambiente).ObterXmlString();
    }

    /// <summary>Configuração mínima do Zeus (singleton) — sem validar schemas (XSD não embarcado).</summary>
    public static void ConfigurarInstancia(int ambiente, Estado cuf)
    {
        var cfg = ConfiguracaoServico.Instancia;
        cfg.cUF = cuf;
        cfg.tpAmb = ambiente == 1 ? TipoAmbiente.Producao : TipoAmbiente.Homologacao;
        cfg.ModeloDocumento = ModeloDocumento.NFe;
        cfg.VersaoLayout = VersaoServico.Versao400;
        cfg.VersaoNFeAutorizacao = VersaoServico.Versao400;
        cfg.ValidarSchemas = false;
    }

    private static dest MontarDest(NotaNfe nota)
    {
        string doc = Dig(nota.DestCnpjCpf);
        bool temIe = !string.IsNullOrWhiteSpace(nota.DestIe) && nota.DestIe.Trim() != "ISENTO";
        var d = new dest(VersaoServico.Versao400)
        {
            xNome = Cortar(Ou(nota.DestNome, "CONSUMIDOR"), 60),
            enderDest = new enderDest
            {
                xLgr = Cortar(Ou(nota.DestLogradouro, "SEM LOGRADOURO"), 60),
                nro = Ou(nota.DestNumero, "S/N"),
                xBairro = Cortar(Ou(nota.DestBairro, "CENTRO"), 60),
                cMun = nota.DestCodMunicipio > 0 ? nota.DestCodMunicipio : 9999999,
                xMun = Cortar(Ou(nota.DestMunicipio, "NAO INFORMADO"), 60),
                UF = Ou(nota.DestUf, "EX"),
                CEP = Dig(nota.DestCep),
                cPais = 1058,
                xPais = "BRASIL",
                fone = Fone(nota.DestTelefone),
            },
            indIEDest = temIe ? indIEDest.ContribuinteICMS : indIEDest.NaoContribuinte,
            IE = temIe ? Dig(nota.DestIe) : null,
        };
        if (doc.Length > 11) d.CNPJ = doc;
        else d.CPF = doc.PadLeft(11, '0');
        return d;
    }

    private static det MontarDet(NotaNfeItem it, int crt)
    {
        var prod = new prod
        {
            cProd = Ou(it.Codigo, it.Numero.ToString()),
            cEAN = "SEM GTIN",
            xProd = Cortar(Ou(it.Descricao, "ITEM"), 120),
            NCM = Ou(Dig(it.Ncm), "00000000"),
            CFOP = int.TryParse(Dig(it.Cfop), out var cfop) && cfop > 0 ? cfop : 5102,
            uCom = Ou(it.Unidade, "UN"),
            qCom = it.Quantidade,
            vUnCom = it.PrecoUnitario,
            vProd = it.TotalProduto,
            cEANTrib = "SEM GTIN",
            uTrib = Ou(it.Unidade, "UN"),
            qTrib = it.Quantidade,
            vUnTrib = it.PrecoUnitario,
            indTot = IndicadorTotal.ValorDoItemCompoeTotalNF,
        };

        ICMS icms = crt == 3
            ? new ICMS
            {
                TipoICMS = new ICMS00
                {
                    orig = OrigemMercadoria.OmNacional,
                    CST = ParseCst(it.Cst),
                    modBC = DeterminacaoBaseIcms.DbiValorOperacao,
                    vBC = it.IcmsBase,
                    pICMS = it.IcmsAliquota,
                    vICMS = it.IcmsValor
                }
            }
            : new ICMS { TipoICMS = new ICMSSN102 { orig = OrigemMercadoria.OmNacional, CSOSN = ParseCsosn(it.Csosn) } };

        var pis = new PIS
        {
            TipoPIS = new PISAliq { CST = CSTPIS.pis01, vBC = it.PisBase, pPIS = it.PisAliquota, vPIS = it.PisValor },
        };
        var cofins = new COFINS
        {
            TipoCOFINS = new COFINSAliq { CST = CSTCOFINS.cofins01, vBC = it.CofinsBase, pCOFINS = it.CofinsAliquota, vCOFINS = it.CofinsValor },
        };

        return new det { nItem = it.Numero, prod = prod, imposto = new imposto { ICMS = icms, PIS = pis, COFINS = cofins } };
    }

    private static Estado ParseEstado(string uf) =>
        Enum.TryParse<Estado>((uf ?? "").Trim().ToUpperInvariant(), out var e) ? e : Estado.SP;

    private static CRT ParseCrt(int crt) => Enum.IsDefined(typeof(CRT), crt) ? (CRT)crt : CRT.RegimeNormal;

    private static Csosnicms ParseCsosn(string csosn) =>
        Enum.TryParse<Csosnicms>("Csosn" + Dig(csosn), out var c) ? c : Csosnicms.Csosn102;

    private static Csticms ParseCst(string cst) =>
        Enum.TryParse<Csticms>("Cst" + Dig(cst), out var c) ? c : Csticms.Cst00;

    private static long? Fone(string? tel)
    {
        string d = Dig(tel);
        return d.Length is >= 6 and <= 14 && long.TryParse(d, out var f) ? f : null;
    }

    private static string Dig(string? s) => string.IsNullOrEmpty(s) ? "" : new string(s.Where(char.IsDigit).ToArray());
    private static string Ou(string? v, string padrao) => string.IsNullOrWhiteSpace(v) ? padrao : v.Trim();
    private static string Cortar(string v, int max) => string.IsNullOrEmpty(v) ? v : (v.Length <= max ? v : v[..max]);
}
