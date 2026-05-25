namespace ParqueaderoInteligente.Application.Helpers;

public static class MembresiaRenovacionHelper
{
    public const int VigenciaMaximaMeses = 12;

    /// <summary>Meses adicionales que se pueden comprar sin superar 12 meses desde el inicio de la membresía.</summary>
    public static int CalcularMesesRenovablesDisponibles(DateTime inicioUtc, DateTime finUtc)
    {
        var finMaximo = inicioUtc.AddMonths(VigenciaMaximaMeses);
        var baseUtc = finUtc > DateTime.UtcNow ? finUtc : DateTime.UtcNow;
        if (baseUtc >= finMaximo)
            return 0;

        var meses = 0;
        for (var m = 1; m <= VigenciaMaximaMeses; m++)
        {
            if (baseUtc.AddMonths(m) <= finMaximo)
                meses = m;
            else
                break;
        }

        return meses;
    }

    public static DateTime CalcularNuevaFechaFin(DateTime finUtc, int mesesAdicionales)
    {
        var baseUtc = finUtc > DateTime.UtcNow ? finUtc : DateTime.UtcNow;
        return baseUtc.AddMonths(mesesAdicionales);
    }

    public static void ValidarMesesRenovacion(DateTime inicioUtc, DateTime finUtc, int mesesAdicionales)
    {
        if (mesesAdicionales < 1)
            throw new InvalidOperationException("Seleccione al menos 1 mes para renovar.");

        var max = CalcularMesesRenovablesDisponibles(inicioUtc, finUtc);
        if (mesesAdicionales > max)
            throw new InvalidOperationException(
                max == 0
                    ? "Su membresía ya alcanzó el límite máximo de 1 año de vigencia."
                    : $"Solo puede renovar hasta {max} mes(es) más (límite total de 1 año).");
    }
}
