namespace ParqueaderoInteligente.Application.Helpers;

/// <summary>Conversión consistente UTC (BD) → hora local del parqueadero (Colombia).</summary>
public static class AppTime
{
    private static readonly TimeZoneInfo Zone = ResolveZone();

    private static TimeZoneInfo ResolveZone()
    {
        foreach (var id in new[] { "America/Bogota", "SA Pacific Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }

        return TimeZoneInfo.Local;
    }

    public static DateTime FromUtc(DateTime value)
    {
        var utc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
        return TimeZoneInfo.ConvertTimeFromUtc(utc, Zone);
    }

    public static DateTime ToUtc(DateTime localDateTime) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(localDateTime, DateTimeKind.Unspecified), Zone);

    public static DateTime LocalNow => FromUtc(DateTime.UtcNow);

    public static DateTime LocalToday => LocalNow.Date;

    public static string FormatDateTime(DateTime utcOrUnspecified) =>
        FromUtc(utcOrUnspecified).ToString("dd/MM/yyyy HH:mm");

    /// <summary>Saludo según la hora local: Buenos días, Buenas tardes o Buenas noches.</summary>
    public static string SaludoPorHora(DateTime? local = null)
    {
        var hora = (local ?? LocalNow).Hour;
        return hora switch
        {
            >= 6 and < 12 => "Buenos días",
            >= 12 and < 19 => "Buenas tardes",
            _ => "Buenas noches"
        };
    }
}
