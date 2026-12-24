using Microsoft.AspNetCore.Mvc;
using SGe.Net.Domain.Integracoes;

namespace SGe.Net.Api.Controllers;

/// <summary>Integrações externas. Por ora: consulta de CNPJ na Receita Federal (via BrasilAPI) p/ prefill de cadastros.
/// Apenas autenticado (sem rotina específica), como os lookups.</summary>
[ApiController]
[Route("api/integracoes")]
public sealed class IntegracoesController(IConsultaCnpjService consulta,
    ILogger<IntegracoesController> logger) : ControllerBase
{
    /// <summary>Consulta dados públicos de um CNPJ (Receita Federal). Não retorna Inscrição Estadual (isso é SEFAZ/Sintegra com cert A1).</summary>
    [HttpGet("cnpj/{cnpj}")]
    public async Task<ActionResult<DadosCnpj>> ConsultarCnpj(string cnpj, CancellationToken ct = default)
    {
        try
        {
            DadosCnpj? dados = await consulta.ConsultarAsync(cnpj, ct);
            return dados is null
                ? NotFound(new { erros = new[] { "CNPJ não encontrado na base da Receita Federal." } })
                : Ok(dados);
        }
        catch (ArgumentException ex)
        {
            logger.LogInformation(ex, "CNPJ inválido informado em consulta externa");
            return BadRequest(new { erros = new[] { ex.Message } });
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
        {
            logger.LogWarning(ex, "Rate limit no serviço externo de CNPJ");
            return StatusCode(429, new { erros = new[] { "Muitas consultas em sequência ao serviço de CNPJ. Aguarde alguns segundos e tente novamente." } });
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Falha no serviço externo de CNPJ");
            return StatusCode(502, new { erros = new[] { "Não foi possível consultar o CNPJ agora (serviço externo indisponível). Tente novamente em instantes." } });
        }
        catch (TaskCanceledException ex)
        {
            logger.LogWarning(ex, "Timeout na consulta externa de CNPJ");
            return StatusCode(504, new { erros = new[] { "A consulta ao CNPJ demorou demais e foi cancelada. Tente novamente." } });
        }
    }
}
