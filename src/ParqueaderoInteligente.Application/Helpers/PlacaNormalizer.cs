using System.Text.RegularExpressions;

namespace ParqueaderoInteligente.Application.Helpers;

/// <summary>Formatos LPR Colombia: ABC123 (carro) y XYZ12A (moto).</summary>
public static class PlacaNormalizer
{
    private static readonly Regex PatronCarro = new(@"^[A-Z]{3}\d{3}$", RegexOptions.Compiled);
    private static readonly Regex PatronMoto = new(@"^[A-Z]{3}\d{2}[A-Z]$", RegexOptions.Compiled);
    private static readonly Regex BuscarCarro = new(@"[A-Z]{3}\d{3}", RegexOptions.Compiled);
    private static readonly Regex BuscarMoto = new(@"[A-Z]{3}\d{2}[A-Z]", RegexOptions.Compiled);

    public static string? Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return null;

        var limpio = new string(texto.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
        if (limpio.Length == 6 && PatronCarro.IsMatch(limpio))
            return limpio;
        if (limpio.Length == 6 && PatronMoto.IsMatch(limpio))
            return limpio;

        return null;
    }

    public static string? ExtraerDeTextoOcr(string? ocrText)
    {
        if (string.IsNullOrWhiteSpace(ocrText))
            return null;

        var upper = ocrText.ToUpperInvariant();

        foreach (Match match in BuscarCarro.Matches(upper))
        {
            var n = Normalizar(match.Value);
            if (n != null) return n;
        }

        foreach (Match match in BuscarMoto.Matches(upper))
        {
            var n = Normalizar(match.Value);
            if (n != null) return n;
        }

        var compact = new string(upper.Where(char.IsLetterOrDigit).ToArray());
        for (var i = 0; i <= compact.Length - 6; i++)
        {
            var n = Normalizar(compact.Substring(i, 6));
            if (n != null) return n;
        }

        return null;
    }

    public static string LimpiarCaracteresOcr(string? texto) =>
        string.IsNullOrWhiteSpace(texto) ? string.Empty : new string(texto.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
}
