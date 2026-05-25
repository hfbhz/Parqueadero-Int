using Microsoft.EntityFrameworkCore;
using ParqueaderoInteligente.Application.DTOs;
using ParqueaderoInteligente.Application.Helpers;
using ParqueaderoInteligente.Application.Interfaces;
using ParqueaderoInteligente.Application.ViewModels;
using ParqueaderoInteligente.Domain.Entities;
using ParqueaderoInteligente.Domain.Enums;
using ParqueaderoInteligente.Domain.Interfaces;
using ParqueaderoInteligente.Infrastructure.Data;
using ParqueaderoInteligente.Infrastructure.Mapping;

namespace ParqueaderoInteligente.Infrastructure.Services;

public class ReservaService : IReservaService
{
    private readonly IUnitOfWork _uow;
    private readonly AppDbContext _context;
    private readonly INotificacionService _notificaciones;
    private readonly IParkingNotificationHub _hub;

    public ReservaService(IUnitOfWork uow, AppDbContext context, INotificacionService notificaciones, IParkingNotificationHub hub)
    {
        _uow = uow;
        _context = context;
        _notificaciones = notificaciones;
        _hub = hub;
    }

    public async Task<IReadOnlyList<ReservaDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = await _context.Reservas.AsNoTracking()
            .Include(r => r.Espacio).Include(r => r.Vehiculo).Include(r => r.Usuario)
            .OrderByDescending(r => r.Inicio)
            .ToListAsync(cancellationToken);
        return list.Select(EntityMapper.ToReservaDto).ToList();
    }

    public async Task<ReservaDto> CrearAsync(ReservaFormViewModel model, string usuarioId, CancellationToken cancellationToken = default)
    {
        var espacio = await _uow.Espacios.GetByIdAsync(model.EspacioId, cancellationToken)
            ?? throw new InvalidOperationException("Espacio no encontrado");
        if (espacio.Estado != EstadoEspacio.Libre)
            throw new InvalidOperationException("El espacio no está disponible.");

        var reserva = new Reserva
        {
            EspacioId = model.EspacioId,
            VehiculoId = model.VehiculoId,
            UsuarioId = usuarioId,
            Inicio = model.Inicio.ToUniversalTime(),
            Fin = model.Fin.ToUniversalTime(),
            FechaLimite = model.Inicio.ToUniversalTime().AddMinutes(15),
            Estado = EstadoReserva.Activa,
            Notas = model.Notas
        };
        espacio.Estado = EstadoEspacio.Reservado;
        await _uow.Reservas.AddAsync(reserva, cancellationToken);
        await _uow.Espacios.UpdateAsync(espacio, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        await _context.Entry(reserva).Reference(r => r.Espacio).LoadAsync(cancellationToken);
        await _context.Entry(reserva).Reference(r => r.Vehiculo).LoadAsync(cancellationToken);
        await _context.Entry(reserva).Reference(r => r.Usuario).LoadAsync(cancellationToken);

        await _notificaciones.CrearAsync(usuarioId, "Reserva confirmada", $"Espacio {espacio.Numero} reservado.", TipoNotificacion.Reserva, cancellationToken);
        await _hub.NotifyEspacioActualizadoAsync(await EntityMapper.ToEspacioDtoAsync(espacio, _context, cancellationToken), cancellationToken);
        await _hub.NotifyDashboardActualizadoAsync(cancellationToken);
        return EntityMapper.ToReservaDto(reserva);
    }

    public async Task CancelarAsync(int id, CancellationToken cancellationToken = default)
    {
        var reserva = await _context.Reservas.Include(r => r.Espacio).FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("Reserva no encontrada");
        reserva.Estado = EstadoReserva.Cancelada;
        if (reserva.Espacio != null && reserva.Espacio.Estado == EstadoEspacio.Reservado)
            reserva.Espacio.Estado = EstadoEspacio.Libre;
        await _uow.Reservas.UpdateAsync(reserva, cancellationToken);
        if (reserva.Espacio != null) await _uow.Espacios.UpdateAsync(reserva.Espacio, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        if (reserva.Espacio != null)
            await _hub.NotifyEspacioActualizadoAsync(await EntityMapper.ToEspacioDtoAsync(reserva.Espacio, _context, cancellationToken), cancellationToken);
        await _hub.NotifyDashboardActualizadoAsync(cancellationToken);
    }

    public async Task ExpirarReservasAsync(CancellationToken cancellationToken = default)
    {
        var expiradas = await _uow.Reservas.GetExpiradasAsync(cancellationToken);
        foreach (var reserva in expiradas)
        {
            reserva.Estado = EstadoReserva.Expirada;
            if (reserva.Espacio != null && reserva.Espacio.Estado == EstadoEspacio.Reservado)
                reserva.Espacio.Estado = EstadoEspacio.Libre;
            await _notificaciones.CrearAsync(reserva.UsuarioId, "Reserva expirada", "Su reserva ha expirado por no presentarse a tiempo.", TipoNotificacion.Reserva, cancellationToken);
        }
        if (expiradas.Count > 0)
        {
            await _uow.SaveChangesAsync(cancellationToken);
            await _hub.NotifyDashboardActualizadoAsync(cancellationToken);
        }
    }

    public async Task<IReadOnlyList<ReservaDto>> GetByUsuarioAsync(string usuarioId, CancellationToken cancellationToken = default)
    {
        var list = await _context.Reservas.AsNoTracking()
            .Include(r => r.Espacio).Include(r => r.Vehiculo).Include(r => r.Usuario)
            .Where(r => r.UsuarioId == usuarioId)
            .OrderByDescending(r => r.Inicio)
            .ToListAsync(cancellationToken);
        return list.Select(EntityMapper.ToReservaDto).ToList();
    }
}

public class TarifaService : ITarifaService
{
    private readonly IUnitOfWork _uow;
    private readonly AppDbContext _context;

    public TarifaService(IUnitOfWork uow, AppDbContext context)
    {
        _uow = uow;
        _context = context;
    }

    public async Task<IReadOnlyList<TarifaDto>> GetAllAsync(CancellationToken cancellationToken = default)
        => (await _uow.Tarifas.GetAllAsync(cancellationToken)).Select(EntityMapper.ToTarifaDto).ToList();

    public async Task<TarifaDto> CreateAsync(TarifaFormViewModel model, CancellationToken cancellationToken = default)
    {
        var entity = new Tarifa { TipoVehiculo = model.TipoVehiculo, PrecioHora = model.PrecioHora, PrecioMinimo = model.PrecioMinimo, Activa = model.Activa };
        await _uow.Tarifas.AddAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        return EntityMapper.ToTarifaDto(entity);
    }

    public async Task UpdateAsync(TarifaFormViewModel model, CancellationToken cancellationToken = default)
    {
        var entity = await _uow.Tarifas.GetByIdAsync(model.Id, cancellationToken) ?? throw new InvalidOperationException("Tarifa no encontrada");
        entity.TipoVehiculo = model.TipoVehiculo;
        entity.PrecioHora = model.PrecioHora;
        entity.PrecioMinimo = model.PrecioMinimo;
        entity.Activa = model.Activa;
        await _uow.Tarifas.UpdateAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _uow.Tarifas.GetByIdAsync(id, cancellationToken) ?? throw new InvalidOperationException("Tarifa no encontrada");
        entity.Activa = false;
        await _uow.Tarifas.UpdateAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
    }

    public async Task<decimal> CalcularTarifaAsync(TipoVehiculo tipo, int minutos, string? usuarioId, CancellationToken cancellationToken = default)
    {
        var desglose = await CalcularDesgloseAsync(tipo, minutos, usuarioId, cancellationToken);
        return desglose.Total;
    }

    public async Task<TarifaDesgloseDto> CalcularDesgloseAsync(TipoVehiculo tipo, int minutos, string? usuarioId, CancellationToken cancellationToken = default)
    {
        var lineas = new List<TarifaDesgloseLineaDto>();

        if (!string.IsNullOrEmpty(usuarioId))
        {
            var membresia = await _context.Membresias.AsNoTracking()
                .Include(m => m.TipoMembresia)
                .Where(m => m.UsuarioId == usuarioId && m.Activa && m.Fin >= DateTime.UtcNow)
                .OrderByDescending(m => m.Fin)
                .FirstOrDefaultAsync(cancellationToken);
            if (membresia != null)
            {
                var nombre = membresia.TipoMembresia?.Nombre ?? "Membresía";
                lineas.Add(new TarifaDesgloseLineaDto("Membresía", $"{nombre} · vence {AppTime.FormatDateTime(membresia.Fin)}", 0));
                lineas.Add(new TarifaDesgloseLineaDto("Parqueo", $"{minutos} min — cubierto por membresía", 0));
                return new TarifaDesgloseDto(0, true, false, minutos, 0, 0, 0, tipo.ToString(), lineas,
                    "Sin cargo. El parqueo está incluido en la membresía activa.");
            }
        }

        var tarifa = await _context.Tarifas.AsNoTracking()
            .FirstOrDefaultAsync(t => t.TipoVehiculo == tipo && t.Activa, cancellationToken);
        var precioHora = tarifa?.PrecioHora ?? 5000;
        var precioMin = tarifa?.PrecioMinimo ?? 5000;
        var horas = Math.Max(1, (int)Math.Ceiling(minutos / 60.0));
        var subtotalHoras = horas * precioHora;
        var total = Math.Max(precioMin, subtotalHoras);
        var minimoAplicado = total > subtotalHoras;

        lineas.Add(new TarifaDesgloseLineaDto("Estacionamiento", $"{minutos} min ({FormatoTiempo(minutos)})", 0));
        lineas.Add(new TarifaDesgloseLineaDto("Tarifa por hora", $"{tipo} · ${precioHora:N0}/h × {horas} h", subtotalHoras));
        if (minimoAplicado)
            lineas.Add(new TarifaDesgloseLineaDto("Cargo mínimo", $"Mínimo ${precioMin:N0} del tipo de vehículo", total - subtotalHoras));

        return new TarifaDesgloseDto(total, false, minimoAplicado, minutos, horas, precioHora, precioMin, tipo.ToString(), lineas,
            "Estimado al salir. Usuario ocasional o sin membresía activa.");
    }

    private static string FormatoTiempo(int minutos)
    {
        if (minutos < 60) return $"{minutos} min";
        var h = minutos / 60;
        var m = minutos % 60;
        return m > 0 ? $"{h} h {m} min" : $"{h} h";
    }
}

public class VehiculoService : IVehiculoService
{
    private readonly AppDbContext _context;
    private readonly IUnitOfWork _uow;

    public VehiculoService(AppDbContext context, IUnitOfWork uow)
    {
        _context = context;
        _uow = uow;
    }

    public async Task<IReadOnlyList<VehiculoDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = await _context.Vehiculos.AsNoTracking().Include(v => v.Usuario).ToListAsync(cancellationToken);
        return list.Select(EntityMapper.ToVehiculoDto).ToList();
    }

    public async Task<IReadOnlyList<VehiculoDto>> GetByUsuarioAsync(string usuarioId, CancellationToken cancellationToken = default)
    {
        var list = await _context.Vehiculos.AsNoTracking().Include(v => v.Usuario).Where(v => v.UsuarioId == usuarioId).ToListAsync(cancellationToken);
        return list.Select(EntityMapper.ToVehiculoDto).ToList();
    }

    public async Task<VehiculoDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var v = await _context.Vehiculos.AsNoTracking().Include(x => x.Usuario)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return v == null ? null : EntityMapper.ToVehiculoDto(v);
    }

    public async Task<VehiculoDto?> GetByPlacaAsync(string placa, CancellationToken cancellationToken = default)
    {
        var v = await _context.Vehiculos.Include(x => x.Usuario).FirstOrDefaultAsync(x => x.Placa == placa.ToUpperInvariant(), cancellationToken);
        return v == null ? null : EntityMapper.ToVehiculoDto(v);
    }

    public async Task<VehiculoDto> CreateAsync(VehiculoFormViewModel model, CancellationToken cancellationToken = default)
    {
        var entity = new Vehiculo
        {
            Placa = model.Placa.ToUpperInvariant(),
            Marca = model.Marca,
            Modelo = model.Modelo,
            Color = model.Color,
            Tipo = model.Tipo,
            FotoUrl = model.FotoUrl,
            UsuarioId = model.UsuarioId ?? throw new InvalidOperationException("Usuario requerido")
        };
        await _uow.Vehiculos.AddAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await _context.Entry(entity).Reference(v => v.Usuario).LoadAsync(cancellationToken);
        return EntityMapper.ToVehiculoDto(entity);
    }

    public async Task UpdateAsync(VehiculoFormViewModel model, CancellationToken cancellationToken = default)
    {
        var entity = await _uow.Vehiculos.GetByIdAsync(model.Id, cancellationToken) ?? throw new InvalidOperationException("Vehículo no encontrado");
        entity.Placa = model.Placa.ToUpperInvariant();
        entity.Marca = model.Marca;
        entity.Modelo = model.Modelo;
        entity.Color = model.Color;
        entity.Tipo = model.Tipo;
        if (model.FotoUrl != null)
            entity.FotoUrl = model.FotoUrl;
        await _uow.Vehiculos.UpdateAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _uow.Vehiculos.GetByIdAsync(id, cancellationToken) ?? throw new InvalidOperationException("Vehículo no encontrado");
        var totalUsuario = await _context.Vehiculos.CountAsync(v => v.UsuarioId == entity.UsuarioId, cancellationToken);
        if (totalUsuario <= 1)
        {
            var tieneMembresiaActiva = await _context.Membresias.AsNoTracking()
                .AnyAsync(m => m.UsuarioId == entity.UsuarioId && m.Activa && m.Fin >= DateTime.UtcNow, cancellationToken);
            if (tieneMembresiaActiva)
                throw new InvalidOperationException("Los clientes con membresía activa deben tener al menos un vehículo registrado.");
        }

        await _uow.Vehiculos.DeleteAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
    }
}
