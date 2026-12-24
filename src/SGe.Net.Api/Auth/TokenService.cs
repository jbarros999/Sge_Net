using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SGe.Net.Application.Auth;

namespace SGe.Net.Api.Auth;

/// <summary>Gera o JWT do usuário autenticado (claims: sub, login e idEmpresa).</summary>
public sealed class TokenService(IConfiguration config)
{
    private const string Issuer = "SGe.Net";

    public string Gerar(UsuarioDto usuario)
    {
        string key = config["Jwt:Key"]!;
        var credenciais = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);

        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new("login", usuario.Login),
            new("idEmpresa", usuario.IdEmpresa.ToString()),
        ];

        var token = new JwtSecurityToken(
            issuer: Issuer, audience: Issuer, claims: claims,
            expires: DateTime.UtcNow.AddHours(8), signingCredentials: credenciais);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
