using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ParqueaderoInteligente.Application.DTOs;
using ParqueaderoInteligente.Application.Helpers;
using ParqueaderoInteligente.Application.Interfaces;
using ParqueaderoInteligente.Application.ViewModels;
using ParqueaderoInteligente.Domain.Constants;
using ParqueaderoInteligente.Domain.Entities;
using ParqueaderoInteligente.Domain.Enums;
using ParqueaderoInteligente.Domain.Interfaces;
using ParqueaderoInteligente.Infrastructure.Data;
using ParqueaderoInteligente.Infrastructure.Helpers;
using ParqueaderoInteligente.Infrastructure.Mapping;
using QRCoder;

namespace ParqueaderoInteligente.Infrastructure.Services;

public class MembresiaService : IMembresiaService
{
    private readonly AppDbContext _context;
    private readonly IUnitOfWork _uow;
    private readonly INotificacionService _notificaciones;
    private readonly IFacturaPdfService _pdfService;

    public MembresiaService(
        AppDbContext context,
        IUnitOfWork uow,
        INotificacionService notificaciones,
        IFacturaPdfService pdfService)
    {
        _context = context;
        _uow = uow;
        _notificaciones = notificaciones;
        _pdfService = pdfService;
    }

    public async Task<IReadOnlyList<MembresiaDto>> GetAllAsync(string? busqueda = null, CancellationToken cancellationToken = default)
    {
        var query = _context.Membresias.AsNoTracking()
            .Include(m => m.TipoMembresia)
            .Include(m => m.Usuario)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var termino = busqueda.Trim();
            var placaTermino = termino.ToUpperInvariant();
            query = query.Where(m =>
                (m.Usuario != null && (
                    m.Usuario.Nombre.Contains(termino)
                    || m.Usuario.Documento.Contains(termino)
                    || (m.Usuario.Email != null && m.Usuario.Email.Contains(termino))))
                || (m.TipoMembresia != null && m.TipoMembresia.Nombre.Contains(termino))
                || _context.Vehiculos.Any(v => v.UsuarioId == m.UsuarioId && v.Placa.Contains(placaTermino)));
        }

        var list = await query
            .OrderByDescending(m => m.Activa)
            .ThenByDescending(m => m.Fin)
            .ThenBy(m => m.Usuario!.Nombre)
            .ToListAsync(cancellationToken);

        var placasPorUsuario = await ObtenerPlacasPorUsuarioAsync(list.Select(m => m.UsuarioId), cancellationToken);
        return list.Select(m => EntityMapper.ToMembresiaDto(m, FormatearPlacas(placasPorUsuario, m.UsuarioId))).ToList();
    }

    public async Task<IReadOnlyList<string>> GetUsuarioIdsConMembresiaActivaAsync(CancellationToken cancellationToken = default)
    {
        var ahora = DateTime.UtcNow;
        return await _context.Membresias.AsNoTracking()
            .Where(m => m.Activa && m.Fin >= ahora)
            .Select(m => m.UsuarioId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task<MembresiaDto?> GetActivaByUsuarioAsync(string usuarioId, CancellationToken cancellationToken = default)
    {
        var m = await _context.Membresias.Include(x => x.TipoMembresia).Include(x => x.Usuario)
            .FirstOrDefaultAsync(x => x.UsuarioId == usuarioId && x.Activa && x.Fin >= DateTime.UtcNow, cancellationToken);
        if (m == null) return null;
        var placasPorUsuario = await ObtenerPlacasPorUsuarioAsync([m.UsuarioId], cancellationToken);
        return EntityMapper.ToMembresiaDto(m, FormatearPlacas(placasPorUsuario, m.UsuarioId));
    }

    public async Task<MembresiaDto> CrearAsync(MembresiaFormViewModel model, CancellationToken cancellationToken = default)
    {
        var tipo = await _uow.TiposMembresia.GetByIdAsync(model.TipoMembresiaId, cancellationToken)
            ?? throw new InvalidOperationException("Tipo de membresía no encontrado");
        var inicio = DateTime.UtcNow;
        var meses = tipo.DuracionMeses > 0
            ? tipo.DuracionMeses
            : Math.Max(1, (int)Math.Round(tipo.DuracionDias / 30.0));
        var membresia = new Membresia
        {
            UsuarioId = model.UsuarioId,
            TipoMembresiaId = model.TipoMembresiaId,
            Inicio = inicio,
            Fin = inicio.AddMonths(meses),
            QrCode = Guid.NewGuid().ToString("N"),
            Activa = true,
            RenovacionAutomatica = model.RenovacionAutomatica
        };
        await _uow.Membresias.AddAsync(membresia, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await _context.Entry(membresia).Reference(m => m.TipoMembresia).LoadAsync(cancellationToken);
        await _context.Entry(membresia).Reference(m => m.Usuario).LoadAsync(cancellationToken);
        var placasPorUsuario = await ObtenerPlacasPorUsuarioAsync([membresia.UsuarioId], cancellationToken);
        return EntityMapper.ToMembresiaDto(membresia, FormatearPlacas(placasPorUsuario, membresia.UsuarioId));
    }

    private static string FormatearPlacas(IReadOnlyDictionary<string, List<string>> placasPorUsuario, string usuarioId)
    {
        if (!placasPorUsuario.TryGetValue(usuarioId, out var placas) || placas.Count == 0)
            return "N/A";
        return string.Join(", ", placas);
    }

    private async Task<IReadOnlyDictionary<string, List<string>>> ObtenerPlacasPorUsuarioAsync(
        IEnumerable<string> usuarioIds,
        CancellationToken cancellationToken)
    {
        var ids = usuarioIds.Distinct().Where(id => !string.IsNullOrWhiteSpace(id)).ToList();
        if (ids.Count == 0)
            return new Dictionary<string, List<string>>();

        var filas = await _context.Vehiculos.AsNoTracking()
            .Where(v => ids.Contains(v.UsuarioId))
            .Select(v => new { v.UsuarioId, v.Placa })
            .ToListAsync(cancellationToken);

        return filas
            .GroupBy(v => v.UsuarioId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => x.Placa).OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToList());
    }

    public async Task<bool> TieneLavadoGratisAsync(string usuarioId, CancellationToken cancellationToken = default) =>
        await _context.Membresias.AsNoTracking()
            .Include(m => m.TipoMembresia)
            .AnyAsync(m =>
                m.UsuarioId == usuarioId
                && m.Activa
                && m.Fin >= DateTime.UtcNow
                && m.TipoMembresia != null
                && m.TipoMembresia.LavadoGratisIncluido,
                cancellationToken);

    public async Task<RenovacionMembresiaResultado> RenovarConPagoAsync(
        string usuarioId,
        int mesesAdicionales,
        MetodoPago metodoPago,
        CancellationToken cancellationToken = default)
    {
        if (metodoPago is not (MetodoPago.Efectivo or MetodoPago.Tarjeta or MetodoPago.Nequi))
            throw new InvalidOperationException("Seleccione un método de pago válido: efectivo, tarjeta o Nequi.");

        var membresia = await _context.Membresias
            .Include(m => m.TipoMembresia)
            .Include(m => m.Usuario)
            .FirstOrDefaultAsync(m => m.UsuarioId == usuarioId && m.Activa && m.Fin >= DateTime.UtcNow, cancellationToken)
            ?? throw new InvalidOperationException("No tiene una membresía activa para renovar.");

        var pendiente = await _context.Pagos.AnyAsync(
            p => p.UsuarioId == usuarioId && !p.Confirmado && p.MembresiaRenovacionId == membresia.Id,
            cancellationToken);
        if (pendiente)
            throw new InvalidOperationException("Ya tiene una renovación pendiente de pago en taquilla. Espere la confirmación del administrador.");

        MembresiaRenovacionHelper.ValidarMesesRenovacion(membresia.Inicio, membresia.Fin, mesesAdicionales);

        var precioMensual = membresia.TipoMembresia?.Precio ?? 0;
        if (precioMensual <= 0)
            throw new InvalidOperationException("El plan de membresía no tiene precio configurado.");

        var monto = precioMensual * mesesAdicionales;
        var planNombre = membresia.TipoMembresia?.Nombre ?? "Membresía";
        var referencia = await ReferenciaPagoHelper.GenerarUnicaAsync(_context.Pagos, cancellationToken);

        if (metodoPago == MetodoPago.Efectivo)
        {
            var pago = new Pago
            {
                Monto = monto,
                Metodo = MetodoPago.Efectivo,
                UsuarioId = usuarioId,
                Referencia = referencia,
                Descripcion = $"Renovación {planNombre} · {mesesAdicionales} mes(es) · pendiente taquilla",
                Fecha = DateTime.UtcNow,
                Confirmado = false,
                MembresiaRenovacionId = membresia.Id,
                MembresiaRenovacionMeses = mesesAdicionales
            };
            await _uow.Pagos.AddAsync(pago, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            await _notificaciones.CrearAsync(
                usuarioId,
                "Renovación pendiente de pago",
                $"Acérquese a la taquilla con la referencia {referencia} para pagar ${monto:N0} en efectivo.",
                TipoNotificacion.Pago,
                cancellationToken);

            return new RenovacionMembresiaResultado(
                Completada: false,
                PendienteTaquilla: true,
                pago.Id,
                monto,
                mesesAdicionales,
                metodoPago,
                null,
                "Acérquese a la taquilla del parqueadero, pague en efectivo y espere que el administrador confirme su pago.");
        }

        var pagoDigital = new Pago
        {
            Monto = monto,
            Metodo = metodoPago,
            UsuarioId = usuarioId,
            Referencia = referencia,
            Descripcion = $"Renovación {planNombre} · {mesesAdicionales} mes(es)",
            Fecha = DateTime.UtcNow,
            Confirmado = true,
            MembresiaRenovacionId = membresia.Id,
            MembresiaRenovacionMeses = mesesAdicionales
        };
        await _uow.Pagos.AddAsync(pagoDigital, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        membresia.Fin = MembresiaRenovacionHelper.CalcularNuevaFechaFin(membresia.Fin, mesesAdicionales);
        membresia.Activa = true;
        await _uow.Membresias.UpdateAsync(membresia, cancellationToken);
        await CrearFacturaMembresiaAsync(membresia, pagoDigital, monto, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        var finLocal = AppTime.FromUtc(membresia.Fin);
        var metodoTxt = metodoPago == MetodoPago.Tarjeta ? "tarjeta" : "Nequi";
        await _notificaciones.CrearAsync(
            usuarioId,
            "Membresía renovada",
            $"Pago con {metodoTxt} por ${monto:N0}. Vigencia hasta el {finLocal:dd/MM/yyyy}.",
            TipoNotificacion.Membresia,
            cancellationToken);

        return new RenovacionMembresiaResultado(
            Completada: true,
            PendienteTaquilla: false,
            pagoDigital.Id,
            monto,
            mesesAdicionales,
            metodoPago,
            membresia.Fin,
            metodoPago == MetodoPago.Tarjeta
                ? $"El monto de ${monto:N0} se descontará de la tarjeta registrada en su cuenta. Membresía vigente hasta el {finLocal:dd/MM/yyyy}."
                : $"El monto de ${monto:N0} se descontará de su cuenta Nequi. Membresía vigente hasta el {finLocal:dd/MM/yyyy}.");
    }

    public async Task<MembresiaDto> ConfirmarRenovacionEfectivoAsync(int pagoId, CancellationToken cancellationToken = default)
    {
        var pago = await _context.Pagos
            .Include(p => p.Usuario)
            .FirstOrDefaultAsync(
                p => p.Id == pagoId && !p.Confirmado && p.MembresiaRenovacionId != null && p.MembresiaRenovacionMeses != null,
                cancellationToken)
            ?? throw new InvalidOperationException("No hay una renovación pendiente asociada a este pago.");

        if (pago.Metodo != MetodoPago.Efectivo)
            throw new InvalidOperationException("Este pago no es de efectivo en taquilla.");

        var membresia = await _context.Membresias
            .Include(m => m.TipoMembresia)
            .Include(m => m.Usuario)
            .FirstOrDefaultAsync(m => m.Id == pago.MembresiaRenovacionId, cancellationToken)
            ?? throw new InvalidOperationException("Membresía no encontrada.");

        var meses = pago.MembresiaRenovacionMeses!.Value;
        MembresiaRenovacionHelper.ValidarMesesRenovacion(membresia.Inicio, membresia.Fin, meses);

        membresia.Fin = MembresiaRenovacionHelper.CalcularNuevaFechaFin(membresia.Fin, meses);
        membresia.Activa = true;
        pago.Confirmado = true;

        await _uow.Membresias.UpdateAsync(membresia, cancellationToken);
        await _uow.Pagos.UpdateAsync(pago, cancellationToken);
        await CrearFacturaMembresiaAsync(membresia, pago, pago.Monto, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        var finLocal = AppTime.FromUtc(membresia.Fin);
        await _notificaciones.CrearAsync(
            membresia.UsuarioId,
            "Pago confirmado · membresía renovada",
            $"Su pago en efectivo fue confirmado. Membresía vigente hasta el {finLocal:dd/MM/yyyy}.",
            TipoNotificacion.Membresia,
            cancellationToken);

        var placasPorUsuario = await ObtenerPlacasPorUsuarioAsync([membresia.UsuarioId], cancellationToken);
        return EntityMapper.ToMembresiaDto(membresia, FormatearPlacas(placasPorUsuario, membresia.UsuarioId));
    }

    public async Task<PagoDto?> GetRenovacionPendientePorUsuarioAsync(string usuarioId, CancellationToken cancellationToken = default)
    {
        var pago = await _context.Pagos.AsNoTracking()
            .Include(p => p.Usuario)
            .Include(p => p.Factura)
            .FirstOrDefaultAsync(
                p => p.UsuarioId == usuarioId && !p.Confirmado && p.MembresiaRenovacionId != null,
                cancellationToken);
        return pago == null ? null : EntityMapper.ToPagoDto(pago);
    }

    public async Task<IReadOnlyList<MembresiaRenovacionMovimientoDto>> ListarHistorialRenovacionesAsync(
        int membresiaId,
        CancellationToken cancellationToken = default)
    {
        var membresia = await _context.Membresias.AsNoTracking()
            .Include(m => m.TipoMembresia)
            .FirstOrDefaultAsync(m => m.Id == membresiaId, cancellationToken);

        var planInicial = membresia?.TipoMembresia?.Nombre ?? "Membresía";

        var pagos = await _context.Pagos.AsNoTracking()
            .Include(p => p.Factura)
            .Where(p => p.MembresiaRenovacionId == membresiaId && p.MembresiaRenovacionMeses != null)
            .OrderByDescending(p => p.Fecha)
            .ThenByDescending(p => p.Id)
            .ToListAsync(cancellationToken);

        return pagos
            .Select(p => MembresiaRenovacionResumenHelper.ToMovimiento(EntityMapper.ToPagoDto(p), planInicial))
            .ToList();
    }

    public async Task<IReadOnlyList<PagoDto>> ListarRenovacionesPendientesEfectivoAsync(CancellationToken cancellationToken = default)
    {
        var list = await _context.Pagos.AsNoTracking()
            .Include(p => p.Usuario)
            .Include(p => p.Factura)
            .Where(p => !p.Confirmado && p.MembresiaRenovacionId != null && p.Metodo == MetodoPago.Efectivo)
            .OrderBy(p => p.Fecha)
            .ToListAsync(cancellationToken);
        return list.Select(EntityMapper.ToPagoDto).ToList();
    }

    private async Task CrearFacturaMembresiaAsync(
        Membresia membresia,
        Pago pago,
        decimal total,
        CancellationToken cancellationToken)
    {
        var existe = await _context.Facturas.AnyAsync(f => f.PagoId == pago.Id, cancellationToken);
        if (existe) return;

        var factura = new Factura
        {
            Numero = $"FM-{DateTime.UtcNow:yyyyMMdd}-{pago.Id:D5}",
            PagoId = pago.Id,
            MembresiaId = membresia.Id,
            Subtotal = total,
            Total = total,
            FechaEmision = DateTime.UtcNow
        };
        await _uow.Facturas.AddAsync(factura, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await _pdfService.GenerarAsync(factura.Id, cancellationToken);
    }

    public async Task<MembresiaDto> EstablecerRenovacionAutomaticaAsync(
        string usuarioId,
        bool activa,
        CancellationToken cancellationToken = default)
    {
        var membresia = await _context.Membresias
            .Include(m => m.TipoMembresia)
            .Include(m => m.Usuario)
            .FirstOrDefaultAsync(m => m.UsuarioId == usuarioId && m.Activa && m.Fin >= DateTime.UtcNow, cancellationToken)
            ?? throw new InvalidOperationException("No tiene una membresía activa.");

        membresia.RenovacionAutomatica = activa;
        await _uow.Membresias.UpdateAsync(membresia, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        var placasPorUsuario = await ObtenerPlacasPorUsuarioAsync([usuarioId], cancellationToken);
        return EntityMapper.ToMembresiaDto(membresia, FormatearPlacas(placasPorUsuario, usuarioId));
    }

    public async Task<IReadOnlyList<TipoMembresiaResumenDto>> ListarTiposActivosAsync(CancellationToken cancellationToken = default)
    {
        var tipos = await _context.TiposMembresia.AsNoTracking()
            .Where(t => t.Activa && t.DuracionMeses > 0)
            .OrderBy(t => t.DuracionMeses)
            .ToListAsync(cancellationToken);

        return tipos.Select(t => new TipoMembresiaResumenDto(
            t.Id,
            t.Nombre,
            t.Descripcion,
            t.Precio,
            t.DuracionMeses,
            t.LavadoGratisIncluido)).ToList();
    }

    public Task<byte[]> GenerarQrAsync(int membresiaId, CancellationToken cancellationToken = default)
    {
        var qr = $"MEM-{membresiaId}";
        using var generator = new QRCodeGenerator();
        var data = generator.CreateQrCode(qr, QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(data);
        return Task.FromResult(png.GetGraphic(20));
    }

    public async Task NotificarVencimientosAsync(CancellationToken cancellationToken = default)
    {
        var proximas = await _context.Membresias.Where(m => m.Activa && m.Fin <= DateTime.UtcNow.AddDays(7) && m.Fin >= DateTime.UtcNow).ToListAsync(cancellationToken);
        foreach (var m in proximas)
            await _notificaciones.CrearAsync(m.UsuarioId, "Membresía por vencer", $"Su membresía vence el {m.Fin:d}.", TipoNotificacion.Membresia, cancellationToken);
    }
}

public class LavadoService : ILavadoService
{
    private readonly AppDbContext _context;
    private readonly IUnitOfWork _uow;
    private readonly INotificacionService _notificaciones;
    private readonly IParkingNotificationHub _hub;

    public LavadoService(AppDbContext context, IUnitOfWork uow, INotificacionService notificaciones, IParkingNotificationHub hub)
    {
        _context = context;
        _uow = uow;
        _notificaciones = notificaciones;
        _hub = hub;
    }

    public async Task<IReadOnlyList<LavadoDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = await _context.Lavados.AsNoTracking().Include(l => l.ServicioLavado).Include(l => l.Vehiculo).Include(l => l.Empleado)
            .OrderBy(l => l.ColaPosicion).ToListAsync(cancellationToken);
        return list.Select(EntityMapper.ToLavadoDto).ToList();
    }

    public async Task<LavadoDto> SolicitarAsync(LavadoFormViewModel model, string usuarioId, CancellationToken cancellationToken = default)
    {
        var servicio = await _uow.ServiciosLavado.GetByIdAsync(model.ServicioLavadoId, cancellationToken)
            ?? throw new InvalidOperationException("Servicio no encontrado");
        if (!servicio.Activo)
            throw new InvalidOperationException("El servicio de lavado seleccionado no está disponible.");
        var cola = await _uow.Lavados.CountAsync(l => l.Estado == EstadoLavado.Pendiente || l.Estado == EstadoLavado.EnProceso, cancellationToken);
        var lavadoGratis = await _context.Membresias.AsNoTracking()
            .Include(m => m.TipoMembresia)
            .AnyAsync(m =>
                m.UsuarioId == usuarioId
                && m.Activa
                && m.Fin >= DateTime.UtcNow
                && m.TipoMembresia != null
                && m.TipoMembresia.LavadoGratisIncluido,
                cancellationToken);
        var precio = lavadoGratis ? 0m : servicio.Precio;
        var lavado = new Lavado
        {
            VehiculoId = model.VehiculoId,
            ServicioLavadoId = model.ServicioLavadoId,
            UsuarioId = usuarioId,
            Estado = EstadoLavado.Pendiente,
            ColaPosicion = cola + 1,
            Precio = precio
        };
        await _uow.Lavados.AddAsync(lavado, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await _context.Entry(lavado).Reference(l => l.ServicioLavado).LoadAsync(cancellationToken);
        await _context.Entry(lavado).Reference(l => l.Vehiculo).LoadAsync(cancellationToken);
        var msgLavado = lavadoGratis
            ? $"Lavado gratis por membresía. Cola #{lavado.ColaPosicion}."
            : $"Su vehículo está en cola #{lavado.ColaPosicion}.";
        await _notificaciones.CrearAsync(usuarioId, "Lavado solicitado", msgLavado, TipoNotificacion.Lavado, cancellationToken);
        await _hub.NotifyDashboardActualizadoAsync(cancellationToken);
        return EntityMapper.ToLavadoDto(lavado);
    }

    public async Task CambiarEstadoAsync(int id, EstadoLavado estado, string? empleadoId, CancellationToken cancellationToken = default)
    {
        var lavado = await _context.Lavados.Include(l => l.ServicioLavado).Include(l => l.Vehiculo).Include(l => l.Empleado)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken) ?? throw new InvalidOperationException("Lavado no encontrado");
        lavado.Estado = estado;
        lavado.EmpleadoId = empleadoId;
        if (estado == EstadoLavado.EnProceso) lavado.Inicio = DateTime.UtcNow;
        if (estado == EstadoLavado.Finalizado) lavado.Fin = DateTime.UtcNow;
        await _uow.Lavados.UpdateAsync(lavado, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await _notificaciones.CrearAsync(lavado.UsuarioId, "Estado de lavado", $"Su lavado ahora está: {estado}.", TipoNotificacion.Lavado, cancellationToken);
        await _hub.NotifyDashboardActualizadoAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LavadoDto>> GetByUsuarioAsync(string usuarioId, CancellationToken cancellationToken = default)
    {
        var list = await _context.Lavados.AsNoTracking().Include(l => l.ServicioLavado).Include(l => l.Vehiculo).Include(l => l.Empleado)
            .Where(l => l.UsuarioId == usuarioId).ToListAsync(cancellationToken);
        return list.Select(EntityMapper.ToLavadoDto).ToList();
    }
}

public class PagoService : IPagoService
{
    private readonly AppDbContext _context;
    private readonly IUnitOfWork _uow;
    private readonly IFacturaPdfService _pdfService;

    public PagoService(AppDbContext context, IUnitOfWork uow, IFacturaPdfService pdfService)
    {
        _context = context;
        _uow = uow;
        _pdfService = pdfService;
    }

    public async Task<IReadOnlyList<PagoDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = await _context.Pagos.AsNoTracking()
            .Include(p => p.Usuario)
            .Include(p => p.Factura)
            .OrderByDescending(p => p.Fecha)
            .ToListAsync(cancellationToken);
        return list.Select(EntityMapper.ToPagoDto).ToList();
    }

    public async Task<PagoDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var pago = await _context.Pagos.AsNoTracking()
            .Include(p => p.Usuario)
            .Include(p => p.Factura)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        return pago == null ? null : EntityMapper.ToPagoDto(pago);
    }

    public async Task<IReadOnlyList<PagoDto>> GetByUsuarioAsync(string usuarioId, CancellationToken cancellationToken = default)
    {
        var list = await _context.Pagos.AsNoTracking()
            .Include(p => p.Usuario)
            .Include(p => p.Factura)
            .Where(p => p.UsuarioId == usuarioId)
            .OrderByDescending(p => p.Fecha)
            .ToListAsync(cancellationToken);
        return list.Select(EntityMapper.ToPagoDto).ToList();
    }

    public async Task<PagoDto> RegistrarPagoAsync(
        decimal monto,
        MetodoPago metodo,
        string usuarioId,
        string? referencia,
        string? descripcion,
        bool confirmado = true,
        int? membresiaRenovacionId = null,
        int? membresiaRenovacionMeses = null,
        CancellationToken cancellationToken = default)
    {
        var refFinal = string.IsNullOrWhiteSpace(referencia)
            ? await ReferenciaPagoHelper.GenerarUnicaAsync(_context.Pagos, cancellationToken)
            : referencia.Trim();
        if (await _context.Pagos.AnyAsync(p => p.Referencia == refFinal, cancellationToken))
            throw new InvalidOperationException("La referencia de pago ya existe.");

        var pago = new Pago
        {
            Monto = monto,
            Metodo = metodo,
            UsuarioId = usuarioId,
            Referencia = refFinal,
            Descripcion = descripcion,
            Fecha = DateTime.UtcNow,
            Confirmado = confirmado,
            MembresiaRenovacionId = membresiaRenovacionId,
            MembresiaRenovacionMeses = membresiaRenovacionMeses
        };
        await _uow.Pagos.AddAsync(pago, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await _context.Entry(pago).Reference(p => p.Usuario).LoadAsync(cancellationToken);
        return EntityMapper.ToPagoDto(pago);
    }

    public async Task<byte[]> GenerarFacturaPdfAsync(int facturaId, CancellationToken cancellationToken = default)
    {
        var path = await _pdfService.GenerarAsync(facturaId, cancellationToken);
        return await File.ReadAllBytesAsync(path, cancellationToken);
    }

    public async Task<string?> GetFacturaPdfUrlAsync(int pagoId, CancellationToken cancellationToken = default)
    {
        var factura = await _context.Facturas.AsNoTracking()
            .FirstOrDefaultAsync(f => f.PagoId == pagoId, cancellationToken);
        if (factura == null) return null;
        await _pdfService.GenerarAsync(factura.Id, cancellationToken);
        return await _context.Facturas.AsNoTracking()
            .Where(f => f.PagoId == pagoId)
            .Select(f => f.PdfUrl)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<string?> GetFacturaPdfUrlParaUsuarioAsync(
        int pagoId,
        string usuarioId,
        CancellationToken cancellationToken = default)
    {
        var pago = await _context.Pagos.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == pagoId && p.UsuarioId == usuarioId, cancellationToken)
            ?? throw new InvalidOperationException("Pago no encontrado.");

        if (pago.MembresiaRenovacionId == null)
            throw new InvalidOperationException("Este pago no corresponde a una renovación de membresía.");

        if (!pago.Confirmado)
            throw new InvalidOperationException("La factura estará disponible cuando el pago sea confirmado.");

        return await GetFacturaPdfUrlAsync(pagoId, cancellationToken);
    }
}

public class NotificacionService : INotificacionService
{
    private readonly IUnitOfWork _uow;
    private readonly INotificationHubService _hub;

    public NotificacionService(IUnitOfWork uow, INotificationHubService hub)
    {
        _uow = uow;
        _hub = hub;
    }

    public async Task<IReadOnlyList<NotificacionDto>> GetByUsuarioAsync(string usuarioId, CancellationToken cancellationToken = default)
        => (await _uow.Notificaciones.FindAsync(n => n.UsuarioId == usuarioId, cancellationToken))
            .OrderByDescending(n => n.Fecha).Select(EntityMapper.ToNotificacionDto).ToList();

    public async Task CrearAsync(string usuarioId, string titulo, string mensaje, TipoNotificacion tipo, CancellationToken cancellationToken = default)
    {
        var n = new Notificacion { UsuarioId = usuarioId, Titulo = titulo, Mensaje = mensaje, Tipo = tipo, Fecha = DateTime.UtcNow };
        await _uow.Notificaciones.AddAsync(n, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await _hub.NotifyUserAsync(usuarioId, EntityMapper.ToNotificacionDto(n), cancellationToken);
    }

    public async Task MarcarLeidaAsync(int id, CancellationToken cancellationToken = default)
    {
        var n = await _uow.Notificaciones.GetByIdAsync(id, cancellationToken) ?? throw new InvalidOperationException("Notificación no encontrada");
        n.Leida = true;
        await _uow.Notificaciones.UpdateAsync(n, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
    }
}

public class HistorialAccesoService : IHistorialAccesoService
{
    private readonly IUnitOfWork _uow;

    public HistorialAccesoService(IUnitOfWork uow) => _uow = uow;

    public async Task RegistrarAsync(string? usuarioId, string? ip, string? userAgent, bool exito, string? detalle, CancellationToken cancellationToken = default)
    {
        await _uow.HistorialAccesos.AddAsync(new HistorialAcceso
        {
            UsuarioId = usuarioId,
            Ip = ip,
            UserAgent = userAgent,
            Exito = exito,
            Detalle = detalle,
            Fecha = DateTime.UtcNow
        }, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
    }
}

public class CapturaPlacaService : ICapturaPlacaService
{
    private readonly IUnitOfWork _uow;
    private readonly IPlateRecognitionService _plateService;
    private readonly IParqueoService _parqueoService;
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _env;

    public CapturaPlacaService(IUnitOfWork uow, IPlateRecognitionService plateService, IParqueoService parqueoService, AppDbContext context, IWebHostEnvironment env)
    {
        _uow = uow;
        _plateService = plateService;
        _parqueoService = parqueoService;
        _context = context;
        _env = env;
    }

    public async Task<IReadOnlyList<CapturaPlacaDto>> GetAllAsync(CancellationToken cancellationToken = default)
        => (await _uow.CapturasPlaca.GetAllAsync(cancellationToken)).OrderByDescending(c => c.Fecha).Select(EntityMapper.ToCapturaPlacaDto).ToList();

    public async Task<CapturaPlacaDto> RegistrarAsync(CapturaPlacaFormViewModel model, Stream? imagen, CancellationToken cancellationToken = default)
    {
        var result = await ProcesarCapturaYAccesoAsync(model, imagen, null, cancellationToken);
        return result.Captura ?? throw new InvalidOperationException(result.Mensaje);
    }

    public async Task<PlateConsultaDto?> ConsultarPlacaAsync(string placa, CancellationToken cancellationToken = default)
    {
        var normalizada = PlacaNormalizer.Normalizar(placa);
        if (normalizada == null)
            return null;

        var vehiculo = await _context.Vehiculos.AsNoTracking()
            .Include(v => v.Usuario)
            .FirstOrDefaultAsync(v => v.Placa == normalizada, cancellationToken);

        if (vehiculo == null)
        {
            return new PlateConsultaDto(
                normalizada, false, true, AppUsers.VisitanteOcasionalNombre, "Ingreso ocasional permitido",
                false, null, null, null,
                false, null, null, true);
        }

        var membresia = await _context.Membresias.AsNoTracking()
            .Include(m => m.TipoMembresia)
            .Where(m => m.UsuarioId == vehiculo.UsuarioId && m.Activa && m.Fin >= DateTime.UtcNow)
            .OrderByDescending(m => m.Fin)
            .FirstOrDefaultAsync(cancellationToken);

        var parqueoActivo = await _parqueoService.GetActivoPorPlacaAsync(normalizada, cancellationToken);
        var membresiaActiva = membresia != null;

        return new PlateConsultaDto(
            normalizada,
            true,
            vehiculo.Usuario?.Activo ?? false,
            vehiculo.Usuario?.Nombre,
            $"{vehiculo.Marca} {vehiculo.Modelo} ({vehiculo.Color})",
            parqueoActivo != null,
            parqueoActivo?.Id,
            parqueoActivo?.Espacio,
            parqueoActivo?.Entrada,
            membresiaActiva,
            membresia?.TipoMembresia?.Nombre,
            membresia?.Fin,
            !membresiaActiva);
    }

    public async Task<PlateScanResultDto> ProcesarCapturaYAccesoAsync(CapturaPlacaFormViewModel model, Stream? imagen, string? operadorId, CancellationToken cancellationToken = default)
    {
        var placa = PlacaNormalizer.Normalizar(model.PlacaManual);
        if (string.IsNullOrWhiteSpace(placa))
            return ResultadoFallido("No se detectó una placa válida. Corrija manualmente e intente de nuevo.");

        var consulta = await ConsultarPlacaAsync(placa, cancellationToken);
        if (consulta == null)
            return ResultadoFallido("Formato de placa inválido.");

        try
        {
            ParqueoDto? parqueo = null;
            string mensaje;

            if (model.TipoCaptura == TipoCaptura.Entrada)
            {
                if (consulta.ParqueoActivo)
                    return ResultadoFallido($"El vehículo ya está dentro (espacio {consulta.EspacioActual}).", consulta);

                parqueo = await _parqueoService.RegistrarEntradaAsync(new EntradaParqueoViewModel { Placa = placa }, operadorId, cancellationToken);
                mensaje = consulta.MembresiaActiva
                    ? $"Entrada registrada — espacio {parqueo.Espacio} · {consulta.TipoMembresia}."
                    : $"Entrada registrada — espacio {parqueo.Espacio} · usuario ocasional (pago al salir).";
            }
            else
            {
                if (!consulta.ParqueoActivo)
                    return ResultadoFallido("No hay parqueo activo para esta placa.", consulta);

                var preview = await _parqueoService.PreviewSalidaPorPlacaAsync(placa, cancellationToken);
                if (preview != null && preview.RequierePago)
                    return ResultadoFallido($"Debe cancelar ${preview.Monto:N0} antes de salir.", consulta);

                parqueo = await _parqueoService.RegistrarSalidaPorPlacaAsync(placa, model.MetodoPagoSalida, true, cancellationToken);
                mensaje = preview?.RequierePago == true
                    ? $"Salida registrada — pago ${parqueo.ValorTotal:N0} confirmado."
                    : "Salida registrada — membresía activa.";
            }

            var ocrResult = imagen != null
                ? await _plateService.ProcesarCapturaAsync(imagen, model.TipoCaptura, placa, model.ConfianzaOcr, cancellationToken)
                : new CapturaPlacaDto(0, "/images/no-image.png", placa, model.ConfianzaOcr ?? 0.95m, model.TipoCaptura, true, DateTime.UtcNow);

            consulta = await ConsultarPlacaAsync(placa, cancellationToken);
            var captura = await GuardarCapturaAsync(ocrResult, model.TipoCaptura, placa, true, parqueo.Id, cancellationToken);
            return new PlateScanResultDto(true, mensaje, captura, consulta, parqueo);
        }
        catch (InvalidOperationException ex)
        {
            return ResultadoFallido(ex.Message, consulta);
        }
    }

    private static PlateScanResultDto ResultadoFallido(string mensaje, PlateConsultaDto? consulta = null) =>
        new(false, mensaje, null, consulta, null);

    private async Task<CapturaPlacaDto> GuardarCapturaAsync(
        CapturaPlacaDto ocrResult, TipoCaptura tipo, string? placa, bool exito, int? parqueoId,
        CancellationToken cancellationToken)
    {
        var entity = new CapturaPlaca
        {
            ImagenUrl = ocrResult.ImagenUrl,
            PlacaDetectada = placa,
            Confianza = ocrResult.Confianza,
            TipoCaptura = tipo,
            Procesada = exito,
            ParqueoId = parqueoId,
            Fecha = DateTime.UtcNow
        };
        await _uow.CapturasPlaca.AddAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        return EntityMapper.ToCapturaPlacaDto(entity);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _uow.CapturasPlaca.GetByIdAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("Captura no encontrada");

        var imagenUrl = entity.ImagenUrl;
        await _uow.CapturasPlaca.DeleteAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(imagenUrl) || !imagenUrl.StartsWith("/uploads/placas/", StringComparison.OrdinalIgnoreCase))
            return;

        var path = Path.Combine(_env.WebRootPath, imagenUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(path))
            File.Delete(path);
    }
}

public class UsuarioService : IUsuarioService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public UsuarioService(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public Task<IReadOnlyList<UsuarioDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        ListarUsuariosAsync(null, ordenPorLlegada: false, descendente: false, cancellationToken);

    public Task<IReadOnlyList<UsuarioDto>> ListarPorLlegadaAsync(string? busqueda, bool descendente = false, CancellationToken cancellationToken = default) =>
        ListarUsuariosAsync(busqueda, ordenPorLlegada: true, descendente, cancellationToken);

    private async Task<IReadOnlyList<UsuarioDto>> ListarUsuariosAsync(
        string? busqueda, bool ordenPorLlegada, bool descendente, CancellationToken cancellationToken)
    {
        var query = _userManager.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var termino = busqueda.Trim();
            query = query.Where(u =>
                u.Nombre.Contains(termino)
                || u.Documento.Contains(termino)
                || (u.Email != null && u.Email.Contains(termino)));
        }

        query = ordenPorLlegada
            ? (descendente ? query.OrderByDescending(u => u.FechaRegistro) : query.OrderBy(u => u.FechaRegistro))
            : query.OrderBy(u => u.Nombre);

        var users = await query.ToListAsync(cancellationToken);
        var result = new List<UsuarioDto>(users.Count);
        foreach (var u in users)
        {
            var roles = await _userManager.GetRolesAsync(u);
            result.Add(new UsuarioDto(u.Id, u.Nombre, u.Documento, u.Email!, u.Telefono, u.Direccion, u.FotoUrl, u.FechaRegistro, u.Activo, roles.ToList()));
        }

        return result;
    }

    public async Task<UsuarioDto?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var u = await _userManager.FindByIdAsync(id);
        if (u == null) return null;
        var roles = await _userManager.GetRolesAsync(u);
        return new UsuarioDto(u.Id, u.Nombre, u.Documento, u.Email!, u.Telefono, u.Direccion, u.FotoUrl, u.FechaRegistro, u.Activo, roles.ToList());
    }

    public async Task<UsuarioDto> CreateAsync(UsuarioFormViewModel model, CancellationToken cancellationToken = default)
    {
        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            Nombre = model.Nombre,
            Documento = model.Documento,
            Telefono = model.Telefono,
            PhoneNumber = model.Telefono,
            Direccion = null,
            FechaRegistro = DateTime.UtcNow,
            Activo = model.Activo,
            EmailConfirmed = true
        };
        var result = await _userManager.CreateAsync(user, model.Password ?? "Cliente123!");
        if (!result.Succeeded) throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));
        foreach (var role in model.Roles.Where(r => AppRoles.All.Contains(r)))
            await _userManager.AddToRoleAsync(user, role);
        return (await GetByIdAsync(user.Id, cancellationToken))!;
    }

    public async Task UpdateAsync(UsuarioFormViewModel model, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(model.Id!) ?? throw new InvalidOperationException("Usuario no encontrado");
        user.Nombre = model.Nombre;
        user.Documento = model.Documento;
        user.Email = model.Email;
        user.UserName = model.Email;
        user.Telefono = model.Telefono;
        user.PhoneNumber = model.Telefono;
        user.Direccion = null;
        user.Activo = model.Activo;
        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
            throw new InvalidOperationException(string.Join(", ", updateResult.Errors.Select(e => e.Description)));

        if (!string.IsNullOrWhiteSpace(model.Password))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var passResult = await _userManager.ResetPasswordAsync(user, token, model.Password);
            if (!passResult.Succeeded)
                throw new InvalidOperationException(string.Join(", ", passResult.Errors.Select(e => e.Description)));
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        foreach (var role in model.Roles.Where(r => AppRoles.All.Contains(r)))
            await _userManager.AddToRoleAsync(user, role);
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id) ?? throw new InvalidOperationException("Usuario no encontrado");
        user.Activo = false;
        await _userManager.UpdateAsync(user);
    }
}
