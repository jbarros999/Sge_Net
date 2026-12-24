namespace SGe.Net.Application.Estoque;

/// <summary>Entrada da tela de movimento manual de estoque (rotina 29). Operacao: "entrada" | "saida" | "quebra".</summary>
public sealed record MovimentoEstoqueInput(
    string Operacao, int IdProduto, decimal Quantidade, decimal? CustoMedio, string? Documento, string? Justificativa);
