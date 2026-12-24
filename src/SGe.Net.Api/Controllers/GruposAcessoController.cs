using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Acessos;
using SGe.Net.Domain.Acessos;

namespace SGe.Net.Api.Controllers;

/// <summary>
/// Grupos de acesso (perfis parametrizáveis) + associação usuário↔grupos. Admin-only. A resolução de
/// permissões efetivas (login/[ExigeRotina]) deriva destes grupos via UsuarioRepository.
/// </summary>
[ApiController]
[Route("api/grupos-acesso")]
[ExigeAdmin]
public sealed class GruposAcessoController(GrupoAcessoService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<GrupoAcessoListItem>>> Listar(CancellationToken ct = default) =>
        Ok(await service.ListarAsync(ct));

    /// <summary>Grade de edição (cabeçalho + telas → rotinas → flags). id=0 = grupo novo.</summary>
    [HttpGet("{id:int}/grade")]
    public async Task<ActionResult<GrupoAcessoGradeDto>> Grade(int id, CancellationToken ct = default) =>
        Ok(await service.ObterGradeAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<int>> Criar([FromBody] GrupoAcessoInputDto dto, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Nome))
            return BadRequest(new { erros = new[] { "Informe o nome do grupo." } });
        return Ok(await service.CriarAsync(dto, ct));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Atualizar(int id, [FromBody] GrupoAcessoInputDto dto, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Nome))
            return BadRequest(new { erros = new[] { "Informe o nome do grupo." } });
        return await service.AtualizarAsync(id, dto, ct) ? NoContent() : NotFound();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Inativar(int id, CancellationToken ct = default) =>
        await service.InativarAsync(id, ct) ? NoContent() : NotFound();

    // --- Associação usuário ↔ grupos ---

    [HttpGet("usuario/{idUsuario:int}")]
    public async Task<ActionResult<IReadOnlyList<int>>> GruposDoUsuario(int idUsuario, CancellationToken ct = default) =>
        Ok(await service.GruposDoUsuarioAsync(idUsuario, ct));

    [HttpPut("usuario/{idUsuario:int}")]
    public async Task<IActionResult> SalvarGruposDoUsuario(
        int idUsuario, [FromBody] SalvarGruposUsuarioRequest req, CancellationToken ct = default)
    {
        await service.SalvarGruposDoUsuarioAsync(idUsuario, req.IdGrupos ?? [], ct);
        return NoContent();
    }
}
