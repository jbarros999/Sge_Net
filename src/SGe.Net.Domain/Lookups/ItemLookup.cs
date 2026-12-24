namespace SGe.Net.Domain.Lookups;

/// <summary>
/// Item genérico de lookup (combo/autocomplete da ficha): id + texto exibível.
/// Init props (não posicional) para o Dapper coagir tinyint/smallint → int no setter.
/// </summary>
public sealed record ItemLookup
{
    public int Id { get; init; }
    public string Descricao { get; init; } = "";
}
