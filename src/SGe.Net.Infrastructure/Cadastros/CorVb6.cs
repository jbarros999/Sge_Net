using System.Globalization;

namespace SGe.Net.Infrastructure.Cadastros;

/// <summary>
/// Converte cor do legado (VB6 OLE color "&amp;HBBGGRR", ordem BGR) para CSS "#RRGGBB".
/// Cores de sistema do VB6 (bit alto setado, ex.: "&amp;H80000005") não têm RGB fixo → "".
/// </summary>
public static class CorVb6
{
    public static string ParaCss(string? cor)
    {
        if (string.IsNullOrWhiteSpace(cor)) return "";

        string hex = cor.Trim();
        if (hex.StartsWith("&H", StringComparison.OrdinalIgnoreCase)) hex = hex[2..];
        if (hex.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) hex = hex[2..];

        if (!uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint v))
            return "";
        if ((v & 0x80000000u) != 0) return ""; // cor de sistema (SystemColor) — sem RGB fixo

        int r = (int)(v & 0xFF);
        int g = (int)((v >> 8) & 0xFF);
        int b = (int)((v >> 16) & 0xFF);
        return $"#{r:X2}{g:X2}{b:X2}";
    }
}
