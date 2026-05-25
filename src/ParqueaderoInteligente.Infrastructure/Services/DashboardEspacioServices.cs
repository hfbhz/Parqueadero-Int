using System.Globalization;
using Microsoft.EntityFrameworkCore;
using ParqueaderoInteligente.Application.DTOs;
using ParqueaderoInteligente.Application.Helpers;
using ParqueaderoInteligente.Application.ViewModels;
using ParqueaderoInteligente.Application.Interfaces;
using ParqueaderoInteligente.Domain.Constants;
using ParqueaderoInteligente.Domain.Enums;
using ParqueaderoInteligente.Domain.Interfaces;
using ParqueaderoInteligente.Infrastructure.Data;
using ParqueaderoInteligente.Infrastructure.Mapping;

namespace ParqueaderoInteligente.Infrastructure.Services;

public class DashboardService : IDashboardService
{
    private readonly AppDbContext _context;
    private readonly IUnitOfWork _uow;
    private readonly IEspacioService _espacios;
    private readonly IMapaLayoutService _mapa;

    public DashboardService(
        AppDbContext context,
        IUnitOfWork uow,
        IEspacioService espacios,
        IMapaLayoutService mapa)
    {
        _context = context;
        _uow = uow;
        _espacios = espacios;
        _mapa = mapa;
    }

    public async Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var espacios = await _uow.Espacios.GetActivosAsync(cancellationToken);
        var recientes = await _uow.Parqueos.GetRecientesAsync(10, cancellationToken);
        var ingresos = await _uow.Parqueos.GetIngresosDelDiaAsync(cancellationToken);
        var reservas = await _uow.Reservas.GetActivasAsync(cancellationToken);
        var lavadosPendientes = await _uow.Lavados.CountAsync(l => l.Estado == EstadoLavado.Pendiente || l.Estado == EstadoLavado.EnProceso, cancellationToken);
        var vehiculosActivos = await _uow.Parqueos.CountAsync(p => p.Activo, cancellationToken);

        var historial = recientes.Select(EntityMapper.ToParqueoRecienteDto).ToList();
        var capacidad = espacios.Count;
        var ocupacion = await GetOcupacionPorHoraAsync(DateOnly.FromDateTime(AppTime.LocalToday), cancellationToken);

        return new DashboardDto(
            espacios.Count(e => e.Estado == EstadoEspacio.Libre),
            espacios.Count(e => e.Estado == EstadoEspacio.Ocupado),
            reservas.Count,
            lavadosPendientes,
            vehiculosActivos,
            ingresos,
            espacios.Count,
            historial,
            ocupacion);
    }

    public Task<IngresosSerieDto> GetIngresosSerieAsync(string periodo, CancellationToken cancellationToken = default)
    {
        var cultura = CultureInfo.GetCultureInfo("es-CO");
        var normalizado = (periodo ?? "hoy").Trim().ToLowerInvariant();
        return normalizado switch
        {
            "hoy" => BuildIngresosHoyAsync(cultura, cancellationToken),
            "diario" => BuildIngresosDiariosAsync(cultura, cancellationToken),
            "mensual" => BuildIngresosMensualesAsync(cultura, cancellationToken),
            _ => BuildIngresosSemanalesAsync(cultura, cancellationToken)
        };
    }

    private async Task<IngresosSerieDto> BuildIngresosHoyAsync(CultureInfo cultura, CancellationToken cancellationToken)
    {
        var hoy = DateOnly.FromDateTime(AppTime.LocalToday);
        var datos = await ObtenerIngresosCerradosDesdeAsync(hoy, cancellationToken);
        var porHora = datos
            .Where(x => DateOnly.FromDateTime(AppTime.FromUtc(x.SalidaUtc)) == hoy)
            .GroupBy(x => AppTime.FromUtc(x.SalidaUtc).Hour)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Valor));

        var horaActual = AppTime.LocalNow.Hour;
        var puntos = new List<IngresoPeriodoDto>();
        for (var h = 0; h < 24; h++)
        {
            var monto = porHora.GetValueOrDefault(h, 0m);
            var etiqueta = h == horaActual ? $"{h:D2}:00 (ahora)" : $"{h:D2}:00";
            puntos.Add(new IngresoPeriodoDto(etiqueta, monto));
        }

        var fechaTexto = Capitalizar(hoy.ToString("dddd d 'de' MMMM", cultura));
        return new IngresosSerieDto(
            "hoy",
            "Ingresos de hoy",
            fechaTexto,
            puntos.Sum(p => p.Monto),
            puntos);
    }

    private async Task<List<(DateTime SalidaUtc, decimal Valor)>> ObtenerIngresosCerradosDesdeAsync(
        DateOnly desde, CancellationToken cancellationToken)
    {
        var inicioUtc = AppTime.ToUtc(desde.ToDateTime(TimeOnly.MinValue));
        var filas = await _context.Parqueos.AsNoTracking()
            .Where(p => p.Salida.HasValue && p.Salida >= inicioUtc)
            .Select(p => new { p.Salida, p.ValorTotal })
            .ToListAsync(cancellationToken);
        return filas.Select(p => (p.Salida!.Value, p.ValorTotal)).ToList();
    }

    private async Task<IngresosSerieDto> BuildIngresosDiariosAsync(CultureInfo cultura, CancellationToken cancellationToken)
    {
        const int dias = 14;
        var hoy = DateOnly.FromDateTime(AppTime.LocalToday);
        var desde = hoy.AddDays(-(dias - 1));
        var datos = await ObtenerIngresosCerradosDesdeAsync(desde, cancellationToken);
        var porDia = datos
            .GroupBy(x => DateOnly.FromDateTime(AppTime.FromUtc(x.SalidaUtc)))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Valor));

        var puntos = new List<IngresoPeriodoDto>();
        for (var d = desde; d <= hoy; d = d.AddDays(1))
        {
            var monto = porDia.GetValueOrDefault(d, 0m);
            var etiqueta = d == hoy ? "Hoy" : d.ToString("ddd d MMM", cultura);
            puntos.Add(new IngresoPeriodoDto(Capitalizar(etiqueta), monto));
        }

        return new IngresosSerieDto(
            "diario",
            "Ingresos por día",
            $"Últimos {dias} días",
            puntos.Sum(p => p.Monto),
            puntos);
    }

    private async Task<IngresosSerieDto> BuildIngresosSemanalesAsync(CultureInfo cultura, CancellationToken cancellationToken)
    {
        const int semanas = 8;
        var hoy = DateOnly.FromDateTime(AppTime.LocalToday);
        var inicioSemanaActual = InicioSemana(hoy);
        var desde = inicioSemanaActual.AddDays(-7 * (semanas - 1));
        var datos = await ObtenerIngresosCerradosDesdeAsync(desde, cancellationToken);
        var porSemana = datos
            .GroupBy(x => InicioSemana(DateOnly.FromDateTime(AppTime.FromUtc(x.SalidaUtc))))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Valor));

        var puntos = new List<IngresoPeriodoDto>();
        for (var i = 0; i < semanas; i++)
        {
            var inicio = desde.AddDays(i * 7);
            var fin = inicio.AddDays(6);
            var monto = porSemana.GetValueOrDefault(inicio, 0m);
            var etiqueta = inicio == inicioSemanaActual
                ? "Esta semana"
                : $"{inicio:dd}–{fin:dd MMM}";
            puntos.Add(new IngresoPeriodoDto(Capitalizar(etiqueta), monto));
        }

        return new IngresosSerieDto(
            "semanal",
            "Ingresos por semana",
            $"Últimas {semanas} semanas",
            puntos.Sum(p => p.Monto),
            puntos);
    }

    private async Task<IngresosSerieDto> BuildIngresosMensualesAsync(CultureInfo cultura, CancellationToken cancellationToken)
    {
        const int meses = 12;
        var hoy = DateOnly.FromDateTime(AppTime.LocalToday);
        var desde = new DateOnly(hoy.Year, hoy.Month, 1).AddMonths(-(meses - 1));
        var datos = await ObtenerIngresosCerradosDesdeAsync(desde, cancellationToken);
        var porMes = datos
            .GroupBy(x =>
            {
                var local = AppTime.FromUtc(x.SalidaUtc);
                return new DateOnly(local.Year, local.Month, 1);
            })
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Valor));

        var puntos = new List<IngresoPeriodoDto>();
        for (var i = 0; i < meses; i++)
        {
            var mes = desde.AddMonths(i);
            var monto = porMes.GetValueOrDefault(mes, 0m);
            var etiqueta = mes.Year == hoy.Year && mes.Month == hoy.Month
                ? "Este mes"
                : mes.ToString("MMM yyyy", cultura);
            puntos.Add(new IngresoPeriodoDto(Capitalizar(etiqueta), monto));
        }

        return new IngresosSerieDto(
            "mensual",
            "Ingresos por mes",
            $"Últimos {meses} meses",
            puntos.Sum(p => p.Monto),
            puntos);
    }

    private static DateOnly InicioSemana(DateOnly fecha)
    {
        var dt = fecha.ToDateTime(TimeOnly.MinValue);
        var diasDesdeLunes = ((int)dt.DayOfWeek + 6) % 7;
        return DateOnly.FromDateTime(dt.AddDays(-diasDesdeLunes));
    }

    private static string Capitalizar(string texto) =>
        string.IsNullOrEmpty(texto) ? texto : char.ToUpper(texto[0], CultureInfo.GetCultureInfo("es-CO")) + texto[1..];

    public async Task<PublicDisplayDto> GetPublicDisplayAsync(CancellationToken cancellationToken = default)
    {
        var espaciosMapa = await _espacios.GetAllAsync(cancellationToken);
        var elementos = await _mapa.GetElementosAsync(cancellationToken);
        var tarifas = (await _uow.Tarifas.GetAllAsync(cancellationToken))
            .Where(t => t.Activa)
            .Select(EntityMapper.ToTarifaDto)
            .ToList();

        return new PublicDisplayDto(
            espaciosMapa.Count(e => e.Estado == EstadoEspacio.Libre),
            espaciosMapa.Count(e => e.Estado == EstadoEspacio.Ocupado),
            espaciosMapa.Count(e => e.Estado == EstadoEspacio.Reservado),
            espaciosMapa.Count(e => e.Estado == EstadoEspacio.Lavado),
            espaciosMapa.Count(e => e.Estado == EstadoEspacio.Mantenimiento),
            espaciosMapa.Count,
            espaciosMapa,
            elementos,
            tarifas);
    }

    public async Task<IReadOnlyList<OcupacionHoraDto>> GetOcupacionPorHoraAsync(
        DateOnly fecha,
        CancellationToken cancellationToken = default)
    {
        var espacios = await _uow.Espacios.GetActivosAsync(cancellationToken);
        return await BuildOcupacionPorHoraAsync(fecha, espacios.Count, cancellationToken);
    }

    private async Task<IReadOnlyList<OcupacionHoraDto>> BuildOcupacionPorHoraAsync(
        DateOnly fecha,
        int capacidad,
        CancellationToken cancellationToken)
    {
        var dia = fecha.ToDateTime(TimeOnly.MinValue);
        var inicioUtc = AppTime.ToUtc(dia);
        var finUtc = AppTime.ToUtc(dia.AddDays(1));

        var parqueos = await _context.Parqueos.AsNoTracking()
            .Where(p => p.Entrada < finUtc && (p.Salida == null || p.Salida >= inicioUtc))
            .Select(p => new { p.Entrada, p.Salida })
            .ToListAsync(cancellationToken);

        var local = parqueos.Select(p => new
        {
            Entrada = AppTime.FromUtc(p.Entrada),
            Salida = p.Salida.HasValue ? AppTime.FromUtc(p.Salida.Value) : (DateTime?)null
        }).ToList();

        var serie = new List<OcupacionHoraDto>(24);
        for (var h = 0; h < 24; h++)
        {
            var inicio = dia.AddHours(h);
            var fin = dia.AddHours(h + 1);

            var entradas = local.Count(p => p.Entrada >= inicio && p.Entrada < fin);
            var salidas = local.Count(p =>
                p.Salida.HasValue && p.Salida.Value >= inicio && p.Salida.Value < fin);
            var enParqueo = local.Count(p =>
                p.Entrada < fin && (!p.Salida.HasValue || p.Salida.Value >= fin));

            serie.Add(new OcupacionHoraDto(h, entradas, salidas, enParqueo, capacidad));
        }

        return serie;
    }
}

public class EspacioService : IEspacioService
{
    private readonly IUnitOfWork _uow;
    private readonly AppDbContext _context;
    private readonly ITarifaService _tarifa;
    private readonly IParkingNotificationHub _hub;

    public EspacioService(IUnitOfWork uow, AppDbContext context, ITarifaService tarifa, IParkingNotificationHub hub)
    {
        _uow = uow;
        _context = context;
        _tarifa = tarifa;
        _hub = hub;
    }

    public async Task<IReadOnlyList<EspacioDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var espacios = await _uow.Espacios.GetActivosAsync(cancellationToken);
        var result = new List<EspacioDto>();
        foreach (var e in espacios)
            result.Add(await EntityMapper.ToEspacioDtoAsync(e, _context, cancellationToken));
        return result;
    }

    public async Task<EspacioDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var e = await _uow.Espacios.GetByIdAsync(id, cancellationToken);
        return e == null ? null : await EntityMapper.ToEspacioDtoAsync(e, _context, cancellationToken);
    }

    public async Task<EspacioDetalleMapaDto?> GetDetalleMapaAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _uow.Espacios.GetByIdAsync(id, cancellationToken);
        if (entity == null || !entity.Activo) return null;

        EspacioVehiculoDetalleDto? vehiculo = null;

        if (entity.Estado == EstadoEspacio.Ocupado)
            vehiculo = await BuildDetalleParqueoActivoAsync(id, cancellationToken);
        else if (entity.Estado == EstadoEspacio.Reservado)
            vehiculo = await BuildDetalleReservaAsync(id, cancellationToken);
        else if (entity.Estado == EstadoEspacio.Lavado)
            vehiculo = await BuildDetalleParqueoActivoAsync(id, cancellationToken)
                ?? new EspacioVehiculoDetalleDto(null, null, "—", "—", "—", "—", "—", "—", "Cupo en lavado", false, null, null, null, null, null, null, false, null, null, null, null, null, "Cupo marcado en servicio de lavado.");
        else if (entity.Estado == EstadoEspacio.Mantenimiento)
            vehiculo = new EspacioVehiculoDetalleDto(null, null, "—", "—", "—", "—", "—", "—", "Mantenimiento", false, null, null, null, null, null, null, false, null, null, null, null, null, "Cupo fuera de servicio por mantenimiento.");

        return new EspacioDetalleMapaDto(entity.Id, entity.Numero, entity.Estado, entity.Rotacion, vehiculo);
    }

    private async Task<EspacioVehiculoDetalleDto?> BuildDetalleParqueoActivoAsync(int espacioId, CancellationToken ct)
    {
        var parqueo = await _context.Parqueos.AsNoTracking()
            .Include(p => p.Vehiculo).ThenInclude(v => v!.Usuario)
            .Include(p => p.Usuario)
            .FirstOrDefaultAsync(p => p.EspacioId == espacioId && p.Activo, ct);
        if (parqueo?.Vehiculo == null) return null;

        var v = parqueo.Vehiculo;
        var minutos = (int)(DateTime.UtcNow - parqueo.Entrada).TotalMinutes;
        var esOcasional = v.Usuario?.Email == AppUsers.VisitanteOcasionalEmail
            || parqueo.Usuario?.Email == AppUsers.VisitanteOcasionalEmail;
        var membresia = await _context.Membresias.AsNoTracking()
            .Include(m => m.TipoMembresia)
            .Where(m => m.UsuarioId == parqueo.UsuarioId && m.Activa && m.Fin >= DateTime.UtcNow)
            .OrderByDescending(m => m.Fin)
            .FirstOrDefaultAsync(ct);
        var membresiaActiva = membresia != null;
        var desglose = await _tarifa.CalcularDesgloseAsync(v.Tipo, minutos, parqueo.UsuarioId, ct);

        var (imgUrl, cropUrl, confianza) = await ObtenerImagenesPlacaAsync(parqueo.Id, ct);

        var lavado = await _context.Lavados.AsNoTracking()
            .Include(l => l.ServicioLavado)
            .Where(l => l.VehiculoId == v.Id && (l.Estado == EstadoLavado.Pendiente || l.Estado == EstadoLavado.EnProceso))
            .OrderByDescending(l => l.FechaSolicitud)
            .FirstOrDefaultAsync(ct);

        var tipoCliente = membresiaActiva ? "Membresía" : esOcasional ? "Ocasional" : "Cliente registrado";

        return new EspacioVehiculoDetalleDto(
            parqueo.Id,
            null,
            v.Placa,
            v.Marca,
            v.Modelo,
            v.Color,
            v.Tipo.ToString(),
            esOcasional ? AppUsers.VisitanteOcasionalNombre : parqueo.Usuario?.Nombre ?? v.Usuario?.Nombre ?? "—",
            tipoCliente,
            membresiaActiva,
            membresia?.TipoMembresia?.Nombre,
            membresia != null ? AppTime.FormatDateTime(membresia.Fin) : null,
            AppTime.FormatDateTime(parqueo.Entrada),
            minutos,
            FormatoTiempoEstadia(minutos),
            desglose.Total,
            desglose.Total > 0 && !desglose.MembresiaActiva,
            imgUrl,
            cropUrl,
            confianza,
            null,
            lavado?.ServicioLavado?.Nombre,
            null,
            desglose);
    }

    private async Task<EspacioVehiculoDetalleDto?> BuildDetalleReservaAsync(int espacioId, CancellationToken ct)
    {
        var reserva = await _context.Reservas.AsNoTracking()
            .Include(r => r.Vehiculo).ThenInclude(v => v!.Usuario)
            .Include(r => r.Usuario)
            .Where(r => r.EspacioId == espacioId && r.Estado == EstadoReserva.Activa)
            .OrderByDescending(r => r.Inicio)
            .FirstOrDefaultAsync(ct);
        if (reserva?.Vehiculo == null) return null;

        var v = reserva.Vehiculo;
        var esOcasional = v.Usuario?.Email == AppUsers.VisitanteOcasionalEmail;
        var membresia = await _context.Membresias.AsNoTracking()
            .Include(m => m.TipoMembresia)
            .Where(m => m.UsuarioId == reserva.UsuarioId && m.Activa && m.Fin >= DateTime.UtcNow)
            .OrderByDescending(m => m.Fin)
            .FirstOrDefaultAsync(ct);
        var membresiaActiva = membresia != null;
        var tipoCliente = membresiaActiva ? "Membresía" : esOcasional ? "Ocasional" : "Cliente registrado";

        return new EspacioVehiculoDetalleDto(
            null,
            reserva.Id,
            v.Placa,
            v.Marca,
            v.Modelo,
            v.Color,
            v.Tipo.ToString(),
            reserva.Usuario?.Nombre ?? v.Usuario?.Nombre ?? "—",
            tipoCliente,
            membresiaActiva,
            membresia?.TipoMembresia?.Nombre,
            membresia != null ? AppTime.FormatDateTime(membresia.Fin) : null,
            AppTime.FormatDateTime(reserva.Inicio),
            null,
            null,
            null,
            false,
            null,
            null,
            null,
            $"{AppTime.FormatDateTime(reserva.Fin)}",
            null,
            "Reserva activa — vehículo aún no ingresó o cupo en espera.");
    }

    private async Task<(string? Url, string? Recorte, decimal? Confianza)> ObtenerImagenesPlacaAsync(int parqueoId, CancellationToken ct)
    {
        var (url, recorte) = await ParqueoImagenHelper.ObtenerImagenPlacaAsync(_context, parqueoId, ct);
        if (url == null) return (null, null, null);

        var captura = await _context.CapturasPlaca.AsNoTracking()
            .Where(c => c.ParqueoId == parqueoId)
            .OrderByDescending(c => c.Fecha)
            .Select(c => (decimal?)c.Confianza)
            .FirstOrDefaultAsync(ct);
        if (captura.HasValue && captura > 0) return (url, recorte, captura);

        var conf = await _context.PlateDetections.AsNoTracking()
            .Where(d => d.ParqueoId == parqueoId)
            .OrderByDescending(d => d.Fecha)
            .Select(d => (decimal?)d.Confianza)
            .FirstOrDefaultAsync(ct);
        return (url, recorte, conf);
    }

    private static string FormatoTiempoEstadia(int minutos)
    {
        if (minutos < 60) return $"{minutos} min";
        var h = minutos / 60;
        var m = minutos % 60;
        return m > 0 ? $"{h} h {m} min" : $"{h} h";
    }

    public async Task<EspacioDto> CreateAsync(EspacioFormViewModel model, CancellationToken cancellationToken = default)
    {
        var entity = new Domain.Entities.Espacio
        {
            Numero = model.Numero,
            PosicionX = model.PosicionX,
            PosicionY = model.PosicionY,
            Ancho = model.Ancho,
            Alto = model.Alto,
            Rotacion = 0,
            Estado = model.Estado,
            Activo = model.Activo
        };
        await _uow.Espacios.AddAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await RenumerarEspaciosActivosAsync(cancellationToken);
        entity = await _uow.Espacios.GetByIdAsync(entity.Id, cancellationToken)
            ?? throw new InvalidOperationException("Espacio no encontrado.");
        var dto = await EntityMapper.ToEspacioDtoAsync(entity, _context, cancellationToken);
        await _hub.NotifyEspacioActualizadoAsync(dto, cancellationToken);
        await _hub.NotifyDashboardActualizadoAsync(cancellationToken);
        return dto;
    }

    private static string FormatoNumeroCupo(int indiceUnoBased) =>
        indiceUnoBased < 100 ? $"E{indiceUnoBased:D2}" : $"E{indiceUnoBased}";

    public async Task<EspacioDto> CreateFromMapaAsync(EspacioMapaCreateDto dto, CancellationToken cancellationToken = default)
    {
        var entity = new Domain.Entities.Espacio
        {
            Numero = "E00",
            PosicionX = dto.PosicionX,
            PosicionY = dto.PosicionY,
            Ancho = dto.Ancho > 0 ? dto.Ancho : 100,
            Alto = dto.Alto > 0 ? dto.Alto : 60,
            Rotacion = NormalizeRotacion(dto.Rotacion),
            Estado = EstadoEspacio.Libre,
            Activo = true
        };
        await _uow.Espacios.AddAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await RenumerarEspaciosActivosAsync(cancellationToken);

        entity = await _uow.Espacios.GetByIdAsync(entity.Id, cancellationToken)
            ?? throw new InvalidOperationException("Espacio no encontrado.");
        var created = await EntityMapper.ToEspacioDtoAsync(entity, _context, cancellationToken);
        await _hub.NotifyEspacioActualizadoAsync(created, cancellationToken);
        await _hub.NotifyDashboardActualizadoAsync(cancellationToken);
        return created;
    }

    private async Task RenumerarEspaciosActivosAsync(CancellationToken cancellationToken)
    {
        var espacios = await _context.Espacios
            .Where(e => e.Activo)
            .OrderBy(e => e.Id)
            .ToListAsync(cancellationToken);

        for (var i = 0; i < espacios.Count; i++)
            espacios[i].Numero = FormatoNumeroCupo(i + 1);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<EspacioDto>> RenumerarActivosAsync(CancellationToken cancellationToken = default)
    {
        await RenumerarEspaciosActivosAsync(cancellationToken);
        return await GetAllAsync(cancellationToken);
    }

    public async Task<EspacioDto> UpdateFromMapaAsync(EspacioMapaSalvarDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _uow.Espacios.GetByIdAsync(dto.Id, cancellationToken)
            ?? throw new InvalidOperationException("Espacio no encontrado.");

        if (!entity.Activo)
            throw new InvalidOperationException("Este cupo no está activo.");

        var numero = NormalizarNumeroCupo(dto.Numero);
        if (await _context.Espacios.AnyAsync(e => e.Activo && e.Id != dto.Id && e.Numero == numero, cancellationToken))
            throw new InvalidOperationException($"Ya existe el cupo {numero}.");

        entity.Numero = numero;
        entity.Estado = dto.Estado;
        entity.Rotacion = NormalizeRotacion(dto.Rotacion);
        await _uow.Espacios.UpdateAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        var result = await EntityMapper.ToEspacioDtoAsync(entity, _context, cancellationToken);
        await _hub.NotifyEspacioActualizadoAsync(result, cancellationToken);
        await _hub.NotifyDashboardActualizadoAsync(cancellationToken);
        return result;
    }

    private static string NormalizarNumeroCupo(string? numero)
    {
        var n = (numero ?? "").Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(n) || n.Length > 10)
            throw new InvalidOperationException("El número del cupo es obligatorio (máx. 10 caracteres).");
        return n;
    }

    public async Task UpdateAsync(EspacioFormViewModel model, CancellationToken cancellationToken = default)
    {
        var entity = await _uow.Espacios.GetByIdAsync(model.Id, cancellationToken) ?? throw new InvalidOperationException("Espacio no encontrado");
        entity.Numero = model.Numero;
        entity.PosicionX = model.PosicionX;
        entity.PosicionY = model.PosicionY;
        entity.Ancho = model.Ancho;
        entity.Alto = model.Alto;
        entity.Estado = model.Estado;
        entity.Activo = model.Activo;
        await _uow.Espacios.UpdateAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        var dto = await EntityMapper.ToEspacioDtoAsync(entity, _context, cancellationToken);
        await _hub.NotifyEspacioActualizadoAsync(dto, cancellationToken);
    }

    public async Task UpdatePosicionAsync(EspacioUpdateDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _uow.Espacios.GetByIdAsync(dto.Id, cancellationToken) ?? throw new InvalidOperationException("Espacio no encontrado");
        entity.PosicionX = dto.PosicionX;
        entity.PosicionY = dto.PosicionY;
        entity.Ancho = dto.Ancho;
        entity.Alto = dto.Alto;
        entity.Rotacion = NormalizeRotacion(dto.Rotacion);
        await _uow.Espacios.UpdateAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await _hub.NotifyEspacioActualizadoAsync(await EntityMapper.ToEspacioDtoAsync(entity, _context, cancellationToken), cancellationToken);
    }

    public async Task<IReadOnlyList<EspacioCupoOpcionDto>> GetCuposLibresAsync(int? excluirEspacioId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.Espacios.AsNoTracking()
            .Where(e => e.Activo && e.Estado == EstadoEspacio.Libre);
        if (excluirEspacioId.HasValue)
            query = query.Where(e => e.Id != excluirEspacioId.Value);
        return await query
            .OrderBy(e => e.Numero)
            .Select(e => new EspacioCupoOpcionDto(e.Id, e.Numero))
            .ToListAsync(cancellationToken);
    }

    public async Task<EspacioTrasladoResultDto> TrasladarVehiculoAsync(EspacioTrasladoDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.EspacioOrigenId == dto.EspacioDestinoId)
            throw new InvalidOperationException("Seleccione un cupo destino distinto al actual.");

        var origen = await _uow.Espacios.GetByIdAsync(dto.EspacioOrigenId, cancellationToken)
            ?? throw new InvalidOperationException("Cupo origen no encontrado.");
        var destino = await _uow.Espacios.GetByIdAsync(dto.EspacioDestinoId, cancellationToken)
            ?? throw new InvalidOperationException("Cupo destino no encontrado.");

        if (!origen.Activo || !destino.Activo)
            throw new InvalidOperationException("Uno de los cupos no está activo.");

        var parqueo = await _context.Parqueos
            .Include(p => p.Vehiculo)
            .FirstOrDefaultAsync(p => p.EspacioId == origen.Id && p.Activo, cancellationToken)
            ?? throw new InvalidOperationException($"No hay vehículo registrado en el cupo {origen.Numero}.");

        if (destino.Estado != EstadoEspacio.Libre)
            throw new InvalidOperationException($"El cupo {destino.Numero} no está libre.");

        if (await _context.Reservas.AnyAsync(r => r.EspacioId == destino.Id && r.Estado == EstadoReserva.Activa, cancellationToken))
            throw new InvalidOperationException($"El cupo {destino.Numero} tiene una reserva activa.");

        parqueo.EspacioId = destino.Id;
        origen.Estado = EstadoEspacio.Libre;
        destino.Estado = EstadoEspacio.Ocupado;

        await _uow.Parqueos.UpdateAsync(parqueo, cancellationToken);
        await _uow.Espacios.UpdateAsync(origen, cancellationToken);
        await _uow.Espacios.UpdateAsync(destino, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        var dtoOrigen = await EntityMapper.ToEspacioDtoAsync(origen, _context, cancellationToken);
        var dtoDestino = await EntityMapper.ToEspacioDtoAsync(destino, _context, cancellationToken);
        await _hub.NotifyEspacioActualizadoAsync(dtoOrigen, cancellationToken);
        await _hub.NotifyEspacioActualizadoAsync(dtoDestino, cancellationToken);
        await _hub.NotifyDashboardActualizadoAsync(cancellationToken);

        var placa = parqueo.Vehiculo?.Placa ?? "vehículo";
        return new EspacioTrasladoResultDto(
            dtoOrigen,
            dtoDestino,
            $"Vehículo {placa} trasladado de {origen.Numero} a {destino.Numero}.");
    }

    public async Task UpdateEstadoAsync(EspacioEstadoDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _uow.Espacios.GetByIdAsync(dto.Id, cancellationToken) ?? throw new InvalidOperationException("Espacio no encontrado");
        entity.Estado = dto.Estado;
        await _uow.Espacios.UpdateAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await _hub.NotifyEspacioActualizadoAsync(await EntityMapper.ToEspacioDtoAsync(entity, _context, cancellationToken), cancellationToken);
        await _hub.NotifyDashboardActualizadoAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<EspacioDto>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _uow.Espacios.GetByIdAsync(id, cancellationToken) ?? throw new InvalidOperationException("Espacio no encontrado");

        if (!entity.Activo)
            throw new InvalidOperationException("Este cupo ya fue eliminado.");

        if (await _context.Parqueos.AnyAsync(p => p.EspacioId == id && p.Activo, cancellationToken))
            throw new InvalidOperationException("No se puede eliminar: hay un vehículo registrado en este cupo.");

        if (await _context.Reservas.AnyAsync(r => r.EspacioId == id && r.Estado == EstadoReserva.Activa, cancellationToken))
            throw new InvalidOperationException("No se puede eliminar: tiene una reserva activa.");

        entity.Activo = false;
        await _uow.Espacios.UpdateAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await RenumerarEspaciosActivosAsync(cancellationToken);
        await _hub.NotifyDashboardActualizadoAsync(cancellationToken);

        var activos = await _uow.Espacios.GetActivosAsync(cancellationToken);
        var result = new List<EspacioDto>();
        foreach (var e in activos)
            result.Add(await EntityMapper.ToEspacioDtoAsync(e, _context, cancellationToken));
        return result;
    }

    private static int NormalizeRotacion(int grados)
    {
        var r = grados % 360;
        return r < 0 ? r + 360 : r;
    }
}
