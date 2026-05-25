namespace ParqueaderoInteligente.Application.Helpers;

public record ServicioLavadoDefinicion(
    string Nombre,
    string Descripcion,
    decimal Precio,
    int DuracionEstimadaMinutos,
    int Orden);

/// <summary>Catálogo oficial de servicios de lavado (solo estos tres).</summary>
public static class ServicioLavadoCatalogo
{
    public const string PremiumMasAspirado = "Lavado premium + aspirado";
    public const string Premium = "Lavado premium";
    public const string SoloAspirada = "Solo aspirada";

    public static readonly IReadOnlyList<ServicioLavadoDefinicion> Servicios =
    [
        new(PremiumMasAspirado, "Lavado exterior premium con cera y aspirado express del interior.", 55_000m, 15, 1),
        new(Premium, "Lavado exterior premium con cera express.", 45_000m, 10, 2),
        new(SoloAspirada, "Aspirado express del interior.", 15_000m, 5, 3)
    ];

    private static readonly Dictionary<string, string> NombresLegacy = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Lavado Básico"] = PremiumMasAspirado,
        ["Lavado Premium"] = Premium,
        ["Aspirado"] = SoloAspirada
    };

    public static int OrdenDe(string nombre) =>
        Servicios.FirstOrDefault(s => s.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase))?.Orden ?? 99;

    public static string FormatearDuracion(int minutos)
    {
        if (minutos < 60) return $"~{minutos} min";
        var h = minutos / 60;
        var m = minutos % 60;
        return m == 0 ? $"~{h} h" : $"~{h} h {m} min";
    }

    public static string? ResolverNombreCanonico(string nombre) =>
        Servicios.Any(s => s.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase))
            ? Servicios.First(s => s.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase)).Nombre
            : NombresLegacy.TryGetValue(nombre, out var canonico) ? canonico : null;
}
