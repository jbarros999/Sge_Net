namespace SGe.Net.Application.Common;

/// <summary>Erros de validação de entrada (mapeados para HTTP 400 no controller).</summary>
public sealed class ValidacaoException(IReadOnlyList<string> erros)
    : Exception("Há erros de validação.")
{
    public IReadOnlyList<string> Erros { get; } = erros;
}
