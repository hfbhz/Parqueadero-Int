using ParqueaderoInteligente.Application.DTOs;
using ParqueaderoInteligente.Application.ViewModels;

namespace ParqueaderoInteligente.Application.Helpers;

public static class ClienteMembresiaHelper
{
    public static ClienteMembresiaViewModel Construir(
        MembresiaDto? membresia,
        IReadOnlyList<VehiculoDto> vehiculos,
        IReadOnlyList<TipoMembresiaResumenDto> planesDisponibles,
        PagoDto? renovacionPagoPendiente = null,
        IReadOnlyList<MembresiaRenovacionMovimientoDto>? historialRenovaciones = null)
    {
        var vm = new ClienteMembresiaViewModel
        {
            Membresia = membresia,
            Vehiculos = vehiculos,
            PlanesDisponibles = planesDisponibles,
            RenovacionPagoPendiente = renovacionPagoPendiente
        };

        if (membresia == null)
            return vm;

        MembresiaRenovacionResumenHelper.AplicarResumenRenovaciones(
            vm,
            membresia,
            historialRenovaciones ?? []);

        var ahoraUtc = DateTime.UtcNow;
        var inicioLocal = AppTime.FromUtc(membresia.Inicio);
        var finLocal = AppTime.FromUtc(membresia.Fin);
        var ahoraLocal = AppTime.LocalNow;

        vm.InicioLocal = inicioLocal;
        vm.FinLocal = finLocal;

        if (finLocal <= ahoraLocal)
        {
            vm.EstaVencida = true;
            vm.EstadoMembresia = "Vencida";
            vm.TiempoRestanteTexto = "Membresía vencida";
            vm.DiasRestantes = 0;
            vm.PorcentajeUsado = 100;
        }
        else
        {
            var restante = finLocal - ahoraLocal;
            vm.DiasRestantes = Math.Max(0, (int)Math.Ceiling(restante.TotalDays));
            vm.PorVencer = vm.DiasRestantes <= 7;
            vm.VenceHoy = finLocal.Date == ahoraLocal.Date;

            vm.TiempoRestanteTexto = FormatearTiempoRestante(restante, vm.DiasRestantes, vm.VenceHoy);
            vm.EstadoMembresia = vm.VenceHoy
                ? "Vence hoy"
                : vm.PorVencer
                    ? "Por vencer"
                    : "Activa";

            var total = membresia.Fin - membresia.Inicio;
            var transcurrido = ahoraUtc - membresia.Inicio;
            vm.DiasTotales = Math.Max(1, (int)Math.Ceiling(total.TotalDays));
            vm.PorcentajeUsado = total.TotalSeconds > 0
                ? (int)Math.Clamp(transcurrido.TotalSeconds / total.TotalSeconds * 100, 0, 100)
                : 0;

            vm.MesesRenovablesMaximos = MembresiaRenovacionHelper.CalcularMesesRenovablesDisponibles(
                membresia.Inicio, membresia.Fin);
            vm.FinMaximoPermitidoLocal = AppTime.FromUtc(membresia.Inicio.AddMonths(MembresiaRenovacionHelper.VigenciaMaximaMeses));
        }

        return vm;
    }

    private static string FormatearTiempoRestante(TimeSpan restante, int diasRestantes, bool venceHoy)
    {
        if (diasRestantes >= 2)
            return $"{diasRestantes} días restantes";
        if (diasRestantes == 1)
            return "1 día restante";
        if (venceHoy && restante.TotalHours >= 1)
            return $"{(int)Math.Ceiling(restante.TotalHours)} hora(s) restante(s)";
        if (restante.TotalMinutes >= 1)
            return $"{(int)Math.Ceiling(restante.TotalMinutes)} minuto(s) restante(s)";
        return "Vence en breve";
    }
}
