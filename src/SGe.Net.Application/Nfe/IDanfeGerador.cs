using SGe.Net.Domain.Empresas;
using SGe.Net.Domain.Nfe;

namespace SGe.Net.Application.Nfe;

/// <summary>
/// Geração do DANFE (Documento Auxiliar da NF-e) em PDF a partir da nota + emitente.
/// Implementação concreta (QuestPDF) vive na Infraestrutura.
/// </summary>
public interface IDanfeGerador
{
    /// <summary>Renderiza o DANFE em PDF (retrato, A4) e devolve os bytes do arquivo.</summary>
    byte[] Gerar(Emitente emitente, NotaNfe nota, int ambiente);
}
