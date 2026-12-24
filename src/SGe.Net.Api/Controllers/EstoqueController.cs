using Microsoft.AspNetCore.Mvc;
using SGe.Net.Api.Auth;
using SGe.Net.Application.Common;
using SGe.Net.Application.Estoque;
using SGe.Net.Domain.Estoque;

namespace SGe.Net.Api.Controllers;

/// <summary>Movimento manual de estoque — entrada/saída/quebra com justificativa. Rotina 29.</summary>
[ApiController]
[Route("api/estoque")]
[ExigeRotina(29)]
public sealed class EstoqueController(EstoqueService service) : ControllerBase
{
    /// <summary>Saldo corrente + custo do produto (p/ a tela mostrar antes de movimentar).</summary>
    [HttpGet("saldo/{idProduto:int}")]
    public async Task<ActionResult<SaldoProduto>> Saldo(int idProduto, CancellationToken ct = default)
    {
        SaldoProduto? s = await service.ObterSaldoAsync(idProduto, ct);
        return s is null ? NotFound() : Ok(s);
    }

    /// <summary>Extrato (razonete) dos últimos movimentos de um produto.</summary>
    [HttpGet("movimentos/{idProduto:int}")]
    public async Task<ActionResult<IReadOnlyList<MovimentoEstoqueItem>>> Movimentos(
        int idProduto, [FromQuery] int limite = 50, CancellationToken ct = default) =>
        Ok(await service.ListarMovimentosAsync(idProduto, limite, ct));

    /// <summary>Lança um movimento manual e devolve o saldo atualizado.</summary>
    [HttpPost("movimentar")]
    public async Task<ActionResult<SaldoProduto>> Movimentar([FromBody] MovimentoEstoqueInput dto, CancellationToken ct = default)
    {
        return Ok(await service.MovimentarAsync(dto, ct));
    }
}
