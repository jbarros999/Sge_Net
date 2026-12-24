using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SGe.Net.Domain.Usuarios;

namespace SGe.Net.Api.Auth;

/// <summary>Ação exigida numa rotina (espelha as flags de _cad_acessos).</summary>
public enum AcaoRotina { Acessar, Incluir, Alterar, Excluir, Consultar, Imprimir }

/// <summary>
/// Enforcement por-rotina (_cad_acessos): aplicado no controller, deriva a ação do verbo HTTP
/// (GET→Acessar, POST→Incluir, PUT/PATCH→Alterar, DELETE→Excluir). Admin (AcessoTotal) passa direto;
/// sem a permissão → 403. O acesso do usuário é carregado uma vez por request (cache em HttpContext.Items).
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class ExigeRotinaAttribute(params int[] idRotinas) : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        AcessoUsuario? acesso = await AcessoResolver.ObterAsync(context.HttpContext);
        if (acesso is null) { context.Result = new UnauthorizedResult(); return; }
        if (acesso.AcessoTotal) return; // admin vê/faz tudo

        AcaoRotina acao = MapearAcao(context.HttpContext.Request.Method);
        // Any-match: basta UMA das rotinas conceder a ação (ex.: Pedido 17 OU 53).
        bool permitido = acesso.Permissoes
            .Where(p => idRotinas.Contains(p.IdRotina))
            .Any(p => Permitido(p, acao));
        if (!permitido)
            context.Result = new ForbidResult(); // 403
    }

    private static AcaoRotina MapearAcao(string metodo) => metodo.ToUpperInvariant() switch
    {
        "POST" => AcaoRotina.Incluir,
        "PUT" or "PATCH" => AcaoRotina.Alterar,
        "DELETE" => AcaoRotina.Excluir,
        _ => AcaoRotina.Acessar, // GET e demais = abrir/consultar a tela
    };

    private static bool Permitido(PermissaoRotina p, AcaoRotina acao) => acao switch
    {
        AcaoRotina.Acessar => p.Acessar,
        AcaoRotina.Incluir => p.Incluir,
        AcaoRotina.Alterar => p.Alterar,
        AcaoRotina.Excluir => p.Excluir,
        AcaoRotina.Consultar => p.Consultar,
        AcaoRotina.Imprimir => p.Imprimir,
        _ => false,
    };
}

/// <summary>Restringe o endpoint a administradores (cad_usuarios.AcessoTotal). Ex.: tela de Permissões.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class ExigeAdminAttribute : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        AcessoUsuario? acesso = await AcessoResolver.ObterAsync(context.HttpContext);
        if (acesso is null) { context.Result = new UnauthorizedResult(); return; }
        if (!acesso.AcessoTotal) context.Result = new ForbidResult();
    }
}

/// <summary>Carrega o acesso do usuário autenticado uma vez por request (idUsuario via claim sub).</summary>
internal static class AcessoResolver
{
    private const string ChaveCache = "__acesso_usuario";

    public static async Task<AcessoUsuario?> ObterAsync(HttpContext ctx)
    {
        if (ctx.User?.Identity?.IsAuthenticated != true)
            return null;

        if (ctx.Items.TryGetValue(ChaveCache, out var existente) && existente is AcessoUsuario cache)
            return cache;

        string? sub = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? ctx.User.FindFirstValue("sub");
        if (!int.TryParse(sub, out int idUsuario))
            return null;

        var repo = ctx.RequestServices.GetRequiredService<IUsuarioRepository>();
        AcessoUsuario acesso = await repo.ObterAcessoAsync(idUsuario, ctx.RequestAborted);
        ctx.Items[ChaveCache] = acesso;
        return acesso;
    }
}
