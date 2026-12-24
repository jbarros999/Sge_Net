using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Common;
using SGe.Net.Application.Usuarios;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Usuarios;

namespace SGe.Net.Api.Controllers;

/// <summary>Cadastro de usuários (cad_usuarios). Senha gravada só como hash PBKDF2.</summary>
[ApiController]
[Route("api/usuarios")]
[ExigeRotina(48)]
public sealed class UsuariosController(UsuarioService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<UsuarioListItemDto>>> Listar(
        [FromQuery] string? termo,
        [FromQuery] string ordenarPor = "login",
        [FromQuery] bool descendente = false,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 50,
        CancellationToken ct = default)
    {
        var filtro = new UsuarioFiltro(termo, ordenarPor, descendente, pagina, tamanho);
        return Ok(await service.ListarAsync(filtro, ct));
    }

    [ExigeAdmin]
    [HttpGet("sem-empresa")]
    public async Task<ActionResult<PagedResult<UsuarioListItemDto>>> ListarSemEmpresa(
        [FromQuery] string? termo,
        [FromQuery] string ordenarPor = "login",
        [FromQuery] bool descendente = false,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 50,
        CancellationToken ct = default)
    {
        var filtro = new UsuarioFiltro(termo, ordenarPor, descendente, pagina, tamanho);
        return Ok(await service.ListarSemEmpresaAsync(filtro, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UsuarioDetalheDto>> Obter(int id, CancellationToken ct = default)
    {
        UsuarioDetalheDto? u = await service.ObterAsync(id, ct);
        return u is null ? NotFound() : Ok(u);
    }

    [ExigeAdmin]
    [HttpGet("sem-empresa/{id:int}")]
    public async Task<ActionResult<UsuarioDetalheDto>> ObterSemEmpresa(int id, CancellationToken ct = default)
    {
        UsuarioDetalheDto? u = await service.ObterSemEmpresaAsync(id, ct);
        return u is null ? NotFound() : Ok(u);
    }

    [HttpPost]
    public async Task<ActionResult<UsuarioDetalheDto>> Criar([FromBody] UsuarioInputDto dto, CancellationToken ct = default)
    {
        UsuarioDetalheDto criado = await service.CriarAsync(dto, ct);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<UsuarioDetalheDto>> Atualizar(int id, [FromBody] UsuarioInputDto dto, CancellationToken ct = default)
    {
        UsuarioDetalheDto? atualizado = await service.AtualizarAsync(id, dto, ct);
        return atualizado is null ? NotFound() : Ok(atualizado);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Inativar(int id, CancellationToken ct = default)
    {
        bool ok = await service.InativarAsync(id, ct);
        return ok ? NoContent() : NotFound();
    }

    [ExigeAdmin]
    [HttpPatch("{id:int}/acesso-total")]
    public async Task<IActionResult> DefinirAcessoTotal(
        int id,
        [FromBody] UsuarioAcessoTotalDto dto,
        CancellationToken ct = default)
    {
        bool ok = await service.DefinirAcessoTotalAsync(id, dto.AcessoTotal, ct);
        return ok ? NoContent() : NotFound();
    }

    [ExigeAdmin]
    [HttpPatch("{id:int}/empresa")]
    public async Task<IActionResult> DefinirEmpresa(
        int id,
        [FromBody] UsuarioEmpresaDto dto,
        CancellationToken ct = default)
    {
        bool ok = await service.DefinirEmpresaAsync(id, dto.IdEmpresa, ct);
        return ok ? NoContent() : NotFound();
    }
}
