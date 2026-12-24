using System.Security.Claims;
using SGe.Net.Domain.Common;

namespace SGe.Net.Api.Auth;

public sealed class EmpresaAtual(IHttpContextAccessor accessor) : IEmpresaAtual
{
    public int IdEmpresa
    {
        get
        {
            string? claim = accessor.HttpContext?.User.FindFirstValue("idEmpresa");
            if (!int.TryParse(claim, out int idEmpresa) || idEmpresa <= 0)
                throw new InvalidOperationException("O token não contém uma empresa válida.");
            return idEmpresa;
        }
    }
}
