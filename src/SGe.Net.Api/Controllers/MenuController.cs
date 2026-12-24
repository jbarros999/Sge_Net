using Microsoft.AspNetCore.Mvc;
using SGe.Net.Domain.Menu;

namespace SGe.Net.Api.Controllers;

/// <summary>Estrutura de menu dirigida por dados (_cad_telas). Base para o controle de acesso.</summary>
[ApiController]
[Route("api/menu")]
public sealed class MenuController(IMenuRepository repo) : ControllerBase
{
    /// <summary>Grupos de menu (telas) na ordem do SGe.</summary>
    [HttpGet("grupos")]
    public async Task<ActionResult<IReadOnlyList<GrupoMenu>>> Grupos(CancellationToken ct = default) =>
        Ok(await repo.GruposAsync(ct));
}
