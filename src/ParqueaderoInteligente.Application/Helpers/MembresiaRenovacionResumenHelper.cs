using System.Text.RegularExpressions;
using ParqueaderoInteligente.Application.DTOs;
using ParqueaderoInteligente.Application.ViewModels;
using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Application.Helpers;

public static class MembresiaRenovacionResumenHelper
{
    public static string EstadoMovimiento(bool confirmado, MetodoPago metodo) =>
        confirmado
            ? "Aplicado"
            : metodo == MetodoPago.Efectivo
                ? "Pendiente taquilla"
                : "Pendiente";

    public static MembresiaRenovacionMovimientoDto ToMovimiento(PagoDto p, string planInicial) =>
        new(
            p.Id,
            p.Fecha,
            p.MembresiaRenovacionMeses ?? 0,
            p.Monto,
            p.Metodo,
            p.Confirmado,
            p.Referencia,
            EstadoMovimiento(p.Confirmado, p.Metodo),
            planInicial,
            p.FacturaId,
            p.FacturaNumero,
            p.FacturaPdfUrl);

    /// <summary>Meses de calendario entre inicio y fin (vigencia total).</summary>
    public static int CalcularMesesVigencia(DateTime inicioUtc, DateTime finUtc)
    {
        if (finUtc <= inicioUtc)
            return 0;

        var meses = (finUtc.Year - inicioUtc.Year) * 12 + (finUtc.Month - inicioUtc.Month);
        if (finUtc.Day > inicioUtc.Day)
            meses++;
        return Math.Max(1, meses);
    }

    /// <summary>Descripción del plan con el total de meses de vigencia (incluye renovaciones).</summary>
    public static string DescripcionConMesesTotales(string? tipoDescripcion, int mesesTotales, bool lavadoGratisIncluido)
    {
        if (!string.IsNullOrWhiteSpace(tipoDescripcion))
        {
            return Regex.Replace(
                tipoDescripcion,
                @"por\s+\d+\s+mes\(es\)",
                $"por {mesesTotales} mes(es)",
                RegexOptions.IgnoreCase);
        }

        return lavadoGratisIncluido
            ? $"Parqueo ilimitado por {mesesTotales} mes(es). Lavado de vehículo gratis."
            : $"Parqueo ilimitado por {mesesTotales} mes(es).";
    }

    public static void AplicarResumenRenovaciones(
        ClienteMembresiaViewModel vm,
        MembresiaDto membresia,
        IReadOnlyList<MembresiaRenovacionMovimientoDto> historial)
    {
        vm.HistorialRenovaciones = historial;
        vm.MesesVigenciaTotal = CalcularMesesVigencia(membresia.Inicio, membresia.Fin);
        vm.MesesPlanInicial = membresia.DuracionMeses > 0 ? membresia.DuracionMeses : vm.MesesVigenciaTotal;
        vm.NombrePlanInicial = membresia.Tipo;
        vm.ValorMensualPlan = membresia.PrecioPlan;

        var confirmados = historial.Where(h => h.Confirmado).ToList();
        vm.MesesAgregadosRenovacion = confirmados.Sum(h => h.Meses);
        vm.TotalPagadoRenovaciones = confirmados.Sum(h => h.Monto);
        vm.ValorPlanInicialEstimado = membresia.PrecioPlan * vm.MesesPlanInicial;

        vm.MesesTotales = Math.Max(vm.MesesVigenciaTotal, vm.MesesPlanInicial + vm.MesesAgregadosRenovacion);
        vm.DescripcionPlanVigente = DescripcionConMesesTotales(
            membresia.TipoDescripcion,
            vm.MesesTotales,
            membresia.LavadoGratisIncluido);
        vm.ValorEstimadoVigencia = membresia.PrecioPlan * vm.MesesTotales;
    }
}
