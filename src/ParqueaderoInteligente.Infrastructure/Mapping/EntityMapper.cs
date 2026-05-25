using ParqueaderoInteligente.Application.DTOs;
using ParqueaderoInteligente.Domain.Entities;
using ParqueaderoInteligente.Domain.Enums;
using ParqueaderoInteligente.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ParqueaderoInteligente.Infrastructure.Mapping;

public static class EntityMapper
{
    public static async Task<EspacioDto> ToEspacioDtoAsync(Espacio e, AppDbContext context, CancellationToken ct = default)
    {
        string? placa = null;
        int? minutos = null;
        if (e.Estado == EstadoEspacio.Ocupado)
        {
            var parqueo = await context.Parqueos
                .Include(p => p.Vehiculo)
                .FirstOrDefaultAsync(p => p.EspacioId == e.Id && p.Activo, ct);
            if (parqueo != null)
            {
                placa = parqueo.Vehiculo?.Placa;
                minutos = (int)(DateTime.UtcNow - parqueo.Entrada).TotalMinutes;
            }
        }

        return new EspacioDto(e.Id, e.Numero, e.PosicionX, e.PosicionY, e.Ancho, e.Alto, e.Rotacion, e.Estado, e.Activo, placa, minutos);
    }

    public static VehiculoDto ToVehiculoDto(Vehiculo v) =>
        new(v.Id, v.Placa, v.Marca, v.Modelo, v.Color, v.Tipo, v.UsuarioId, v.Usuario?.Nombre, v.FotoUrl);

    public static ParqueoDto ToParqueoDto(
        Parqueo p,
        string? imagenPlacaUrl = null,
        string? imagenRecorteUrl = null,
        int? facturaId = null,
        string? facturaNumero = null,
        string? facturaPdfUrl = null,
        decimal? valorMostrar = null,
        bool valorEnVivo = false) =>
        new(p.Id, p.Entrada, p.Salida, p.TiempoTotalMinutos, valorMostrar ?? p.ValorTotal, p.Activo,
            p.Vehiculo?.Placa ?? "", p.Espacio?.Numero ?? "", p.Usuario?.Nombre ?? "",
            p.EspacioId, imagenPlacaUrl, imagenRecorteUrl, facturaId, facturaNumero, facturaPdfUrl, valorEnVivo);

    public static ParqueoRecienteDto ToParqueoRecienteDto(Parqueo p) =>
        new(p.Id, p.Vehiculo?.Placa ?? "", p.Espacio?.Numero ?? "", p.Entrada, p.Salida, p.ValorTotal, p.Activo, p.EspacioId);

    public static ReservaDto ToReservaDto(Reserva r) =>
        new(r.Id, r.Inicio, r.Fin, r.FechaLimite, r.Estado, r.Espacio?.Numero ?? "", r.Vehiculo?.Placa ?? "", r.Usuario?.Nombre ?? "");

    public static MembresiaDto ToMembresiaDto(Membresia m, string placasTexto = "N/A") =>
        new(
            m.Id,
            m.TipoMembresia?.Nombre ?? "",
            m.Inicio,
            m.Fin,
            m.Activa,
            m.QrCode,
            m.Usuario?.Nombre ?? "",
            m.TipoMembresia?.DuracionMeses ?? 0,
            m.TipoMembresia?.LavadoGratisIncluido ?? false,
            m.UsuarioId,
            placasTexto,
            m.Usuario?.Documento ?? "",
            m.Usuario?.Email,
            m.Usuario?.Telefono,
            m.TipoMembresiaId,
            m.RenovacionAutomatica,
            m.TipoMembresia?.Descripcion ?? "",
            m.TipoMembresia?.Precio ?? 0);

    public static PagoDto ToPagoDto(Pago p) =>
        new(
            p.Id,
            p.Monto,
            p.Metodo,
            p.Fecha,
            p.Referencia,
            p.Descripcion,
            p.Usuario?.Nombre ?? "",
            p.Factura?.Id,
            p.Factura?.Numero,
            p.Factura?.PdfUrl,
            p.Factura?.ParqueoId,
            p.Confirmado,
            p.MembresiaRenovacionId,
            p.MembresiaRenovacionMeses,
            p.UsuarioId);

    public static LavadoDto ToLavadoDto(Lavado l) =>
        new(l.Id, l.ServicioLavado?.Nombre ?? "", l.Vehiculo?.Placa ?? "", l.Estado, l.ColaPosicion, l.Precio, l.Empleado?.Nombre, l.FechaSolicitud);

    public static NotificacionDto ToNotificacionDto(Notificacion n) =>
        new(n.Id, n.Titulo, n.Mensaje, n.Tipo, n.Leida, n.Fecha);

    public static TarifaDto ToTarifaDto(Tarifa t) =>
        new(t.Id, t.TipoVehiculo, t.PrecioHora, t.PrecioMinimo, t.Activa);

    public static CapturaPlacaDto ToCapturaPlacaDto(CapturaPlaca c) =>
        new(c.Id, c.ImagenUrl, c.PlacaDetectada, c.Confianza, c.TipoCaptura, c.Procesada, c.Fecha, c.ParqueoId);
}
