using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Auth;
using SGe.Net.Domain.Empresas;

namespace SGe.Net.Api.Controllers;

/// <summary>Autenticação (login contra cad_usuarios). Devolve JWT + permissões do usuário.</summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    AuthService auth, TokenService tokens, IEmpresaRepository empresas) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("empresas")]
    public async Task<ActionResult<IReadOnlyList<EmpresaLoginOpcao>>> ListarEmpresas(CancellationToken ct = default) =>
        Ok(await empresas.ListarOpcoesLoginAsync(ct));

    [AllowAnonymous]
    [HttpPost("login")]
    [EnableRateLimiting("auth-login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req, CancellationToken ct = default)
    {
        LoginResultado? resultado = await auth.LoginAsync(req, ct);
        if (resultado is null)
            return Unauthorized(new { erro = "Login ou senha inválidos." });

        return Ok(new
        {
            token = tokens.Gerar(resultado.Usuario),
            usuario = resultado.Usuario,
            acessoTotal = resultado.AcessoTotal,
            permissoes = resultado.Permissoes,
        });
    }

    [HttpPost("alterar-senha")]
    [EnableRateLimiting("auth-password")]
    public async Task<IActionResult> AlterarSenha(
        [FromBody] AlterarSenhaRequest req,
        CancellationToken ct = default)
    {
        string? login = User.FindFirst("login")?.Value;
        string? empresa = User.FindFirst("idEmpresa")?.Value;
        if (string.IsNullOrEmpty(login) || !int.TryParse(empresa, out int idEmpresa))
            return Unauthorized();

        bool alterada = await auth.AlterarSenhaAsync(login, idEmpresa, req, ct);
        return alterada
            ? NoContent()
            : Unauthorized(new { erro = "Senha atual inválida." });
    }
}
