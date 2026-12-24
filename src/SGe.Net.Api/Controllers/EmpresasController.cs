using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Common;
using SGe.Net.Application.Empresas;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Empresas;

namespace SGe.Net.Api.Controllers;

/// <summary>Cadastro de Empresa / Emitente (cad_empresas — identidade + fiscal + SMTP). Rotina 117.</summary>
[ApiController]
[Route("api/empresas")]
[ExigeRotina(117)]
public sealed class EmpresasController(EmpresaService service, IEmpresaRepository repository) : ControllerBase
{
    [ExigeAdmin]
    [HttpGet("opcoes")]
    public async Task<ActionResult<IReadOnlyList<EmpresaLoginOpcao>>> Opcoes(CancellationToken ct = default)
        => Ok(await repository.ListarOpcoesLoginAsync(ct));

    [HttpGet]
    public async Task<ActionResult<PagedResult<EmpresaListItem>>> Listar(
        [FromQuery] string? termo,
        [FromQuery] string ordenarPor = "razaoSocial",
        [FromQuery] bool descendente = false,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 50,
        CancellationToken ct = default)
    {
        var filtro = new EmpresaFiltro(termo, ordenarPor, descendente, pagina, tamanho);
        return Ok(await service.ListarAsync(filtro, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EmpresaDetalhe>> Obter(int id, CancellationToken ct = default)
    {
        EmpresaDetalhe? e = await service.ObterAsync(id, ct);
        return e is null ? NotFound() : Ok(e);
    }

    [HttpPost]
    [ExigeAdmin]
    public async Task<ActionResult<EmpresaDetalhe>> Criar([FromBody] EmpresaDetalhe dto, CancellationToken ct = default)
    {
        EmpresaDetalhe criado = await service.CriarAsync(dto, ct);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<EmpresaDetalhe>> Atualizar(int id, [FromBody] EmpresaDetalhe dto, CancellationToken ct = default)
    {
        EmpresaDetalhe? atualizado = await service.AtualizarAsync(id, dto, ct);
        return atualizado is null ? NotFound() : Ok(atualizado);
    }
}
