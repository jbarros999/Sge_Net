using SGe.Net.Application.Common;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Empresas;

namespace SGe.Net.Application.Empresas;

/// <summary>Use cases do cadastro de Empresa/Emitente (cad_empresas — identidade + fiscal + SMTP). Rotina 117.</summary>
public sealed class EmpresaService(IEmpresaRepository repositorio)
{
    public Task<PagedResult<EmpresaListItem>> ListarAsync(EmpresaFiltro filtro, CancellationToken ct = default) =>
        repositorio.ListarAsync(filtro, ct);

    public Task<EmpresaDetalhe?> ObterAsync(int id, CancellationToken ct = default) => repositorio.ObterAsync(id, ct);

    public async Task<EmpresaDetalhe> CriarAsync(EmpresaDetalhe dto, CancellationToken ct = default)
    {
        Validar(dto);
        int id = await repositorio.CriarAsync(dto, ct);
        return dto with { Id = id, SenhaSmtp = "" };
    }

    public async Task<EmpresaDetalhe?> AtualizarAsync(int id, EmpresaDetalhe dto, CancellationToken ct = default)
    {
        Validar(dto);
        bool ok = await repositorio.AtualizarAsync(id, dto, ct);
        return ok ? await repositorio.ObterAsync(id, ct) : null;
    }

    private static void Validar(EmpresaDetalhe e)
    {
        var erros = new List<string>();
        if (string.IsNullOrWhiteSpace(e.RazaoSocial))
            erros.Add("A razão social é obrigatória.");
        if (e.Crt is not (1 or 2 or 3))
            erros.Add("O CRT deve ser 1, 2 ou 3.");
        if (erros.Count > 0)
            throw new ValidacaoException(erros);
    }
}
