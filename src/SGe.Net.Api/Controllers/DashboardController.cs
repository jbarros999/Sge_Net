using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Dashboard;
using SGe.Net.Domain.Dashboard;

namespace SGe.Net.Api.Controllers;

/// <summary>
/// Área de Trabalho (home): resumo de contas/cheques/estoque/vendas. Read-only, autenticado. Cada bloco
/// é calculado só se o usuário tem permissão na área (A Receber 19 / A Pagar 18 / Cheques 75 / Vendas 17
/// / Estoque-Produtos 12) — admin vê todos. Sem permissão, o bloco nem volta no JSON.
/// </summary>
[ApiController]
[Route("api/dashboard")]
public sealed class DashboardController(DashboardService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DashboardResumo>> Resumo(CancellationToken ct = default)
    {
        var acesso = await AcessoResolver.ObterAsync(HttpContext);
        if (acesso is null) return Unauthorized();

        bool Pode(int idRotina) => acesso.AcessoTotal
            || acesso.Permissoes.Any(p => p.IdRotina == idRotina && p.Acessar);

        var filtro = new DashboardFiltro(
            Receber: Pode(19), Pagar: Pode(18), Cheques: Pode(75), Estoque: Pode(12), Vendas: Pode(17));
        return Ok(await service.ResumoAsync(filtro, ct));
    }
}
