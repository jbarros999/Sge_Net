using System.Text;
using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Common;
using SGe.Net.Application.Nfe;
using SGe.Net.Application.NotasFiscais;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.NotasFiscais;

namespace SGe.Net.Api.Controllers;

/// <summary>Notas Fiscais (rotina 22). Geradas pelo Confirmar do pedido; consulta, cancelar e NF-e.</summary>
[ApiController]
[Route("api/notas")]
[ExigeRotina(22)]
public sealed class NotasController(NotaFiscalService service, NfeService nfe) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<NotaListItemDto>>> Listar(
        [FromQuery] string? termo = null,
        [FromQuery] string ordenarPor = "emissao",
        [FromQuery] bool descendente = true,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 50,
        [FromQuery] Dictionary<string, string>? filtros = null,
        CancellationToken ct = default) =>
        Ok(await service.ListarAsync(new NotaFiltro(termo, ordenarPor, descendente, pagina, tamanho, filtros), ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<NotaDto>> Obter(int id, CancellationToken ct = default)
    {
        NotaDto? n = await service.ObterAsync(id, ct);
        return n is null ? NotFound() : Ok(n);
    }

    /// <summary>Cancela a nota (status Cancelada) + estorna financeiro e estoque do pedido.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancelar(int id, CancellationToken ct = default)
    {
        bool ok = await service.CancelarAsync(id, ct);
        return ok ? NoContent() : NotFound();
    }

    /// <summary>Emite uma nota REFERENCIADA (tipo: complementar | ajuste | devolucao) a partir desta nota.
    /// Devolução reverte estoque + estorna o financeiro; complementar/ajuste exigem Valor.</summary>
    [HttpPost("{id:int}/referenciar")]
    public async Task<IActionResult> Referenciar(int id, [FromBody] NotaReferenciadaRequest req, CancellationToken ct = default)
    {
        int? novo = await service.GerarReferenciadaAsync(id, req.Tipo, req.Valor, req.Cfop, req.Observacao, ct);
        return novo is null ? NotFound() : CreatedAtAction(nameof(Obter), new { id = novo }, new { id = novo });
    }

    /// <summary>Transmite a NF-e (gera chave + XML → SEFAZ/stub → grava autorização).</summary>
    [HttpPost("{id:int}/transmitir")]
    public async Task<ActionResult<NfeResultadoDto>> Transmitir(int id, CancellationToken ct = default)
    {
        return Ok(await nfe.TransmitirAsync(id, ct));
    }

    [HttpPost("transmitir-lote")]
    public async Task<ActionResult<IReadOnlyList<NfeLoteResultadoDto>>> TransmitirLote(
        [FromBody] NfeLoteRequest req, CancellationToken ct = default)
    {
        if (req.Ids is null || req.Ids.Count == 0)
            return BadRequest(new { erros = new[] { "Selecione ao menos uma nota fiscal." } });
        return Ok(await nfe.TransmitirLoteAsync(req.Ids, ct));
    }

    /// <summary>Baixa o XML da NF-e gerado a partir da nota.</summary>
    [HttpGet("{id:int}/xml")]
    public async Task<IActionResult> Xml(int id, CancellationToken ct = default)
    {
        string? xml = await nfe.ObterXmlAsync(id, ct);
        return xml is null ? NotFound() : File(Encoding.UTF8.GetBytes(xml), "application/xml", $"nfe-{id}.xml");
    }

    /// <summary>Baixa o DANFE (PDF) da nota. Funciona antes ou depois da transmissão.</summary>
    [HttpGet("{id:int}/danfe")]
    public async Task<IActionResult> Danfe(int id, CancellationToken ct = default)
    {
        byte[]? pdf = await nfe.GerarDanfeAsync(id, ct);
        return pdf is null ? NotFound() : File(pdf, "application/pdf", $"danfe-{id}.pdf");
    }

    /// <summary>Cancela a NF-e (evento) + estorna financeiro e estoque. Exige justificativa (≥15 chars).</summary>
    [HttpPost("{id:int}/cancelar-nfe")]
    public async Task<IActionResult> CancelarNfe(int id, [FromBody] CancelarNfeRequest req, CancellationToken ct = default)
    {
        bool ok = await nfe.CancelarNfeAsync(id, req.Justificativa, ct);
        return ok ? NoContent() : NotFound();
    }

    public sealed record CancelarNfeRequest(string Justificativa);
    public sealed record NotaReferenciadaRequest(string Tipo, decimal Valor = 0, string? Cfop = null, string? Observacao = null);
}
