using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SGe.Net.Application.Nfe;
using SGe.Net.Domain.Empresas;
using SGe.Net.Domain.Nfe;

namespace SGe.Net.Infrastructure.Nfe;

/// <summary>
/// Gera o DANFE (retrato, A4) em PDF via QuestPDF. Layout representativo do leiaute oficial: canhoto,
/// identificação do emitente, bloco DANFE com chave + código de barras Code128C, destinatário, cálculo
/// do imposto, transportador, itens e dados adicionais. Em homologação (ambiente 2) imprime a tarja
/// "SEM VALOR FISCAL".
/// </summary>
public sealed class DanfeGerador : IDanfeGerador
{
    private static readonly CultureInfo Br = CultureInfo.GetCultureInfo("pt-BR");

    static DanfeGerador() => QuestPDF.Settings.License = LicenseType.Community;

    public byte[] Gerar(Emitente emit, NotaNfe nota, int ambiente)
    {
        bool homolog = ambiente != 1;

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(14);
                page.DefaultTextStyle(t => t.FontSize(7).FontFamily(Fonts.Arial));

                page.Content().Column(col =>
                {
                    Canhoto(col, emit, nota);
                    col.Item().PaddingTop(4).Element(c => Cabecalho(c, emit, nota, homolog));
                    Destinatario(col, nota);
                    CalculoImposto(col, nota);
                    Transportador(col);
                    Itens(col, nota);
                    DadosAdicionais(col, nota, homolog);
                });

                page.Footer().AlignRight().Text(t =>
                {
                    t.Span("DANFE gerado por SGe.Net — ").FontSize(6).FontColor(Colors.Grey.Medium);
                    t.CurrentPageNumber().FontSize(6).FontColor(Colors.Grey.Medium);
                    t.Span("/").FontSize(6).FontColor(Colors.Grey.Medium);
                    t.TotalPages().FontSize(6).FontColor(Colors.Grey.Medium);
                });
            });
        });

        return doc.GeneratePdf();
    }

    // ---------- blocos ----------

    private static void Canhoto(ColumnDescriptor col, Emitente emit, NotaNfe nota)
    {
        col.Item().Border(1).BorderColor(Colors.Black).Row(row =>
        {
            row.RelativeItem().Padding(3).Text(t =>
            {
                t.Span("RECEBEMOS DE ").FontSize(6);
                t.Span(Ou(emit.RazaoSocial, "EMITENTE")).FontSize(6).Bold();
                t.Span(" OS PRODUTOS/SERVIÇOS CONSTANTES DA NOTA FISCAL ELETRÔNICA INDICADA AO LADO.").FontSize(6);
                t.EmptyLine();
                t.Span("DATA DE RECEBIMENTO: ______/______/__________      IDENTIFICAÇÃO E ASSINATURA DO RECEBEDOR: ____________________________").FontSize(6);
            });
            row.ConstantItem(110).Border(1).BorderColor(Colors.Black).Padding(3).Column(c =>
            {
                c.Item().AlignCenter().Text("NF-e").Bold().FontSize(9);
                c.Item().AlignCenter().Text($"Nº {nota.Numero:000000000}").FontSize(7);
                c.Item().AlignCenter().Text($"SÉRIE {Ou(nota.Serie, "1")}").FontSize(7);
            });
        });
    }

    private static void Cabecalho(IContainer container, Emitente emit, NotaNfe nota, bool homolog)
    {
        container.Border(1).BorderColor(Colors.Black).Row(row =>
        {
            // Emitente
            row.RelativeItem(4).Padding(4).Column(c =>
            {
                c.Item().Text(Ou(emit.RazaoSocial, "EMITENTE NÃO CONFIGURADO")).Bold().FontSize(10);
                if (!string.IsNullOrWhiteSpace(emit.Fantasia))
                    c.Item().Text(emit.Fantasia).FontSize(7);
                c.Item().PaddingTop(2).Text($"{Ou(emit.Logradouro, "")}, {Ou(emit.Numero, "S/N")} - {Ou(emit.Bairro, "")}").FontSize(7);
                c.Item().Text($"{Ou(emit.Municipio, "")} - {Ou(emit.Uf, "")}   CEP {Cep(emit.Cep)}").FontSize(7);
                c.Item().Text($"Fone: {emit.Telefone}").FontSize(7);
            });

            // Bloco DANFE central
            row.RelativeItem(2).BorderLeft(1).BorderRight(1).BorderColor(Colors.Black).Padding(4).Column(c =>
            {
                c.Item().AlignCenter().Text("DANFE").Bold().FontSize(13);
                c.Item().AlignCenter().Text("Documento Auxiliar da\nNota Fiscal Eletrônica").FontSize(6);
                c.Item().PaddingTop(3).Row(r =>
                {
                    r.RelativeItem().Column(e =>
                    {
                        e.Item().AlignCenter().Text("0 - ENTRADA").FontSize(6);
                        e.Item().AlignCenter().Text("1 - SAÍDA").FontSize(6);
                    });
                    r.ConstantItem(22).Border(1).BorderColor(Colors.Black).AlignCenter().AlignMiddle().Text("1").Bold().FontSize(10);
                });
                c.Item().PaddingTop(2).AlignCenter().Text($"Nº {nota.Numero:000000000}").Bold().FontSize(8);
                c.Item().AlignCenter().Text($"SÉRIE {Ou(nota.Serie, "1")}").FontSize(7);
                c.Item().AlignCenter().Text("FOLHA 1/1").FontSize(6);
            });

            // Chave + código de barras
            row.RelativeItem(4).Padding(4).Column(c =>
            {
                c.Item().Element(e => Barcode128(e, SoDigitos(nota.ChaveAcesso)));
                c.Item().PaddingTop(2).Text("CHAVE DE ACESSO").FontSize(6).Bold();
                c.Item().Text(ChaveFmt(nota.ChaveAcesso)).FontSize(7).FontFamily(Fonts.Consolas);
                c.Item().PaddingTop(3).Text("Consulta de autenticidade no portal nacional da NF-e\nwww.nfe.fazenda.gov.br/portal ou no site da Sefaz autorizadora").FontSize(5.5f);
            });
        });
    }

    private static void Destinatario(ColumnDescriptor col, NotaNfe nota)
    {
        col.Item().PaddingTop(2).Row(row =>
        {
            Campo(row, 6, "NATUREZA DA OPERAÇÃO", Ou(nota.NaturezaOp, "VENDA"));
            Campo(row, 5, "PROTOCOLO DE AUTORIZAÇÃO DE USO",
                string.IsNullOrWhiteSpace(nota.Protocolo) ? "— (não transmitida)" : nota.Protocolo);
        });
        col.Item().Row(row =>
        {
            Campo(row, 6, "INSCRIÇÃO ESTADUAL", nota.DestIe);
            Campo(row, 5, "CNPJ / CPF", DocFmt(nota.DestCnpjCpf));
        });

        col.Item().PaddingTop(4).Text("DESTINATÁRIO / REMETENTE").Bold().FontSize(8);
        col.Item().Row(row =>
        {
            Campo(row, 8, "NOME / RAZÃO SOCIAL", nota.DestNome);
            Campo(row, 3, "CNPJ / CPF", DocFmt(nota.DestCnpjCpf));
        });
        col.Item().Row(row =>
        {
            Campo(row, 6, "ENDEREÇO", $"{nota.DestLogradouro}, {Ou(nota.DestNumero, "S/N")} - {nota.DestBairro}");
            Campo(row, 3, "MUNICÍPIO", nota.DestMunicipio);
            Campo(row, 1, "UF", nota.DestUf);
            Campo(row, 2, "CEP", Cep(nota.DestCep));
        });
    }

    private static void CalculoImposto(ColumnDescriptor col, NotaNfe nota)
    {
        col.Item().PaddingTop(4).Text("CÁLCULO DO IMPOSTO").Bold().FontSize(8);
        col.Item().Row(row =>
        {
            Campo(row, 3, "BASE DE CÁLCULO DO ICMS", Money(nota.IcmsBase));
            Campo(row, 3, "VALOR DO ICMS", Money(nota.IcmsValor));
            Campo(row, 3, "BASE DE CÁLCULO ICMS ST", Money(0));
            Campo(row, 3, "VALOR DO ICMS ST", Money(nota.IcmsValorSt));
            Campo(row, 3, "VALOR TOTAL DOS PRODUTOS", Money(nota.TotalProduto));
        });
        col.Item().Row(row =>
        {
            Campo(row, 3, "VALOR DO FRETE", Money(nota.Frete));
            Campo(row, 3, "VALOR DO SEGURO", Money(nota.Seguro));
            Campo(row, 3, "DESCONTO", Money(nota.Desconto));
            Campo(row, 3, "OUTRAS DESPESAS", Money(nota.Despesas));
            Campo(row, 3, "VALOR DO IPI", Money(nota.IpiValor));
        });
        col.Item().Row(row =>
        {
            Campo(row, 3, "VALOR DO PIS", Money(nota.Pis));
            Campo(row, 3, "VALOR DA COFINS", Money(nota.Cofins));
            Campo(row, 6, "", "");
            row.RelativeItem(3).Border(1).BorderColor(Colors.Black).Background(Colors.Grey.Lighten3).Padding(3).Column(c =>
            {
                c.Item().Text("VALOR TOTAL DA NOTA").FontSize(6).Bold();
                c.Item().AlignRight().Text(Money(nota.TotalNota)).Bold().FontSize(10);
            });
        });
    }

    private static void Transportador(ColumnDescriptor col)
    {
        col.Item().PaddingTop(4).Text("TRANSPORTADOR / VOLUMES TRANSPORTADOS").Bold().FontSize(8);
        col.Item().Row(row =>
        {
            Campo(row, 6, "NOME / RAZÃO SOCIAL", "");
            Campo(row, 2, "FRETE POR CONTA", "9 - SEM FRETE");
            Campo(row, 3, "PLACA DO VEÍCULO", "");
        });
    }

    private static void Itens(ColumnDescriptor col, NotaNfe nota)
    {
        col.Item().PaddingTop(4).Text("DADOS DO PRODUTO / SERVIÇO").Bold().FontSize(8);
        col.Item().Table(table =>
        {
            table.ColumnsDefinition(c =>
            {
                c.ConstantColumn(38);  // código
                c.RelativeColumn();    // descrição
                c.ConstantColumn(46);  // NCM
                c.ConstantColumn(26);  // CFOP
                c.ConstantColumn(20);  // UN
                c.ConstantColumn(40);  // qtd
                c.ConstantColumn(46);  // v.unit
                c.ConstantColumn(48);  // v.total
                c.ConstantColumn(46);  // BC ICMS
                c.ConstantColumn(40);  // v.ICMS
                c.ConstantColumn(28);  // aliq ICMS
                c.ConstantColumn(40);  // v.IPI
            });

            table.Header(h =>
            {
                Th(h, "CÓDIGO"); Th(h, "DESCRIÇÃO"); Th(h, "NCM"); Th(h, "CFOP"); Th(h, "UN");
                Th(h, "QTD"); Th(h, "V.UNIT"); Th(h, "V.TOTAL"); Th(h, "BC ICMS"); Th(h, "V.ICMS");
                Th(h, "ALÍQ"); Th(h, "V.IPI");
            });

            foreach (var it in nota.Itens)
            {
                Td(table, it.Codigo, left: true);
                Td(table, it.Descricao, left: true);
                Td(table, it.Ncm);
                Td(table, it.Cfop);
                Td(table, it.Unidade);
                Td(table, Qtd(it.Quantidade));
                Td(table, Money(it.PrecoUnitario));
                Td(table, Money(it.TotalProduto));
                Td(table, Money(it.IcmsBase));
                Td(table, Money(it.IcmsValor));
                Td(table, it.IcmsAliquota.ToString("0.##", Br));
                Td(table, Money(it.IpiValor));
            }
        });
    }

    private static void DadosAdicionais(ColumnDescriptor col, NotaNfe nota, bool homolog)
    {
        string info = homolog
            ? "AMBIENTE DE HOMOLOGAÇÃO — SEM VALOR FISCAL."
            : "Documento emitido por SGe.Net.";
        col.Item().PaddingTop(4).Text("DADOS ADICIONAIS").Bold().FontSize(8);
        col.Item().Border(1).BorderColor(Colors.Black).MinHeight(40).Padding(4).Text(info).FontSize(7);

        if (homolog)
            col.Item().PaddingTop(6).AlignCenter().Text("NF-e SEM VALOR FISCAL")
                .Bold().FontSize(14).FontColor(Colors.Red.Medium);
    }

    // ---------- helpers de layout ----------

    private static void Campo(RowDescriptor row, uint peso, string label, string valor) =>
        row.RelativeItem(peso).Border(1).BorderColor(Colors.Black).Padding(3).Column(c =>
        {
            c.Item().Text(label).FontSize(5.5f).FontColor(Colors.Grey.Darken1);
            c.Item().Text(string.IsNullOrWhiteSpace(valor) ? " " : valor).FontSize(8);
        });

    private static void Th(TableCellDescriptor h, string txt) =>
        h.Cell().Border(1).BorderColor(Colors.Black).Background(Colors.Grey.Lighten2)
            .Padding(2).AlignCenter().Text(txt).FontSize(6).Bold();

    private static void Td(TableDescriptor t, string txt, bool left = false)
    {
        var cell = t.Cell().Border(1).BorderColor(Colors.Grey.Medium).Padding(2);
        var aligned = left ? cell.AlignLeft() : cell.AlignRight();
        aligned.Text(txt ?? "").FontSize(6);
    }

    // ---------- código de barras Code128C ----------

    private static void Barcode128(IContainer container, string digitos)
    {
        // chave deve ter 44 dígitos (par); se vazia/ímpar, desenha vazio.
        if (string.IsNullOrEmpty(digitos) || digitos.Length % 2 != 0)
        {
            container.Height(36);
            return;
        }

        var valores = new List<int> { 105 }; // Start C
        for (int i = 0; i < digitos.Length; i += 2)
            valores.Add(int.Parse(digitos.Substring(i, 2)));

        long soma = 105;
        for (int k = 1; k < valores.Count; k++) soma += (long)valores[k] * k;
        valores.Add((int)(soma % 103)); // checksum
        valores.Add(106);               // Stop

        // sequência de runs (largura em módulos, alternando barra/espaço a partir de barra)
        var runs = new List<(bool bar, int mod)>();
        foreach (int v in valores)
        {
            string p = Patterns[v];
            for (int j = 0; j < p.Length; j++)
                runs.Add((j % 2 == 0, p[j] - '0'));
        }

        const float moduloPt = 0.68f; // ~277 módulos → ~188pt, cabe na coluna da chave sem estourar
        const float altura = 36f;
        container.Height(altura).Row(row =>
        {
            foreach (var (bar, mod) in runs)
            {
                var item = row.ConstantItem(mod * moduloPt).Height(altura);
                if (bar) item.Background(Colors.Black);
            }
        });
    }

    /// <summary>Padrões de largura (barra/espaço) do Code128, valores 0..106 (105=Start C, 106=Stop).</summary>
    private static readonly string[] Patterns =
    [
        "212222","222122","222221","121223","121322","131222","122213","122312","132212","221213",
        "221312","231212","112232","122132","122231","113222","123122","123221","223211","221132",
        "221231","213212","223112","312131","311222","321122","321221","312212","322112","322211",
        "212123","212321","232121","111323","131123","131321","112313","132113","132311","211313",
        "231113","231311","112133","112331","132131","113123","113321","133121","313121","211331",
        "231131","213113","213311","213131","311123","311321","331121","312113","312311","332111",
        "314111","221411","431111","111224","111422","121124","121421","141122","141221","112214",
        "112412","122114","122411","142112","142211","241211","221114","413111","241112","134111",
        "111242","121142","121241","114212","124112","124211","411212","421112","421211","212141",
        "214121","412121","111143","111341","131141","114113","114311","411113","411311","113141",
        "114131","311141","411131","211412","211214","211232","2331112"
    ];

    // ---------- formatação ----------

    private static string Money(decimal v) => v.ToString("N2", Br);
    private static string Qtd(decimal v) => v.ToString("0.####", Br);
    private static string Ou(string? v, string padrao) => string.IsNullOrWhiteSpace(v) ? padrao : v.Trim();
    private static string SoDigitos(string? s) => string.IsNullOrEmpty(s) ? "" : new string(s.Where(char.IsDigit).ToArray());

    private static string ChaveFmt(string? chave)
    {
        string d = SoDigitos(chave);
        if (d.Length != 44) return string.IsNullOrWhiteSpace(chave) ? "—" : chave!;
        var sb = new System.Text.StringBuilder(54);
        for (int i = 0; i < 44; i += 4) sb.Append(d.AsSpan(i, 4)).Append(' ');
        return sb.ToString().Trim();
    }

    private static string Cep(string? cep)
    {
        string d = SoDigitos(cep);
        return d.Length == 8 ? $"{d[..5]}-{d[5..]}" : (cep ?? "");
    }

    private static string DocFmt(string? doc)
    {
        string d = SoDigitos(doc);
        return d.Length switch
        {
            11 => $"{d[..3]}.{d.Substring(3, 3)}.{d.Substring(6, 3)}-{d[9..]}",
            14 => $"{d[..2]}.{d.Substring(2, 3)}.{d.Substring(5, 3)}/{d.Substring(8, 4)}-{d[12..]}",
            _ => doc ?? "",
        };
    }
}
