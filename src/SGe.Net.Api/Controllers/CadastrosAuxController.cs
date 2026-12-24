using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.CadastrosAux;
using SGe.Net.Application.Common;
using SGe.Net.Domain.Common;

namespace SGe.Net.Api.Controllers;

/// <summary>
/// CRUD genérico dos cadastros auxiliares (dirigido por metadados — CadastrosAuxRegistry).
/// Um endpoint serve qualquer tabela whitelistada: /api/aux/{slug}. Autenticado (como os demais
/// auxiliares "sem rotina"); gating fino por rotina pode ser adicionado depois via metadado.
/// </summary>
[ApiController]
[Route("api/aux/{slug}")]
[ExigeAdmin]
public sealed class CadastrosAuxController(ICadastroAuxRepository repositorio) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<Dictionary<string, object?>>>> Listar(
        string slug,
        [FromQuery] string? termo,
        [FromQuery] string? ordenarPor,
        [FromQuery] bool descendente = false,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 50,
        CancellationToken ct = default)
    {
        var meta = CadastrosAuxRegistry.Resolver(slug);
        if (meta is null) return NotFound();
        var filtro = new CadastroAuxFiltro(termo, ordenarPor, descendente, pagina, tamanho);
        return Ok(await repositorio.ListarAsync(meta, filtro, ct));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<Dictionary<string, object?>>> Obter(string slug, long id, CancellationToken ct = default)
    {
        var meta = CadastrosAuxRegistry.Resolver(slug);
        if (meta is null) return NotFound();
        var r = await repositorio.ObterAsync(meta, id, ct);
        return r is null ? NotFound() : Ok(r);
    }

    [HttpPost]
    public async Task<ActionResult<Dictionary<string, object?>>> Criar(
        string slug, [FromBody] Dictionary<string, JsonElement> dados, CancellationToken ct = default)
    {
        var meta = CadastrosAuxRegistry.Resolver(slug);
        if (meta is null) return NotFound();
        var valores = ConverterValores(dados);
        var erros = await repositorio.ValidarAsync(meta, null, valores, ct);
        if (erros.Count > 0) throw new ValidacaoException(erros);
        long id = await repositorio.CriarAsync(meta, valores, ct);
        var criado = await repositorio.ObterAsync(meta, id, ct);
        return CreatedAtAction(nameof(Obter), new { slug, id }, criado);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<Dictionary<string, object?>>> Atualizar(
        string slug, long id, [FromBody] Dictionary<string, JsonElement> dados, CancellationToken ct = default)
    {
        var meta = CadastrosAuxRegistry.Resolver(slug);
        if (meta is null) return NotFound();
        var valores = ConverterValores(dados);
        var erros = await repositorio.ValidarAsync(meta, id, valores, ct);
        if (erros.Count > 0) throw new ValidacaoException(erros);
        bool ok = await repositorio.AtualizarAsync(meta, id, valores, ct);
        if (!ok) return NotFound();
        return Ok(await repositorio.ObterAsync(meta, id, ct));
    }

    /// <summary>Converte os valores JSON do request em tipos CLR p/ parametrizar o Dapper.</summary>
    private static Dictionary<string, object?> ConverterValores(Dictionary<string, JsonElement> dados)
    {
        var r = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var (chave, v) in dados)
        {
            r[chave] = v.ValueKind switch
            {
                JsonValueKind.String => v.GetString(),
                JsonValueKind.Number => v.TryGetInt64(out var l) ? l : v.GetDecimal(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Null or JsonValueKind.Undefined => null,
                _ => v.GetRawText(),
            };
        }
        return r;
    }
}
