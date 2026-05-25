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

namespace ParqueaderoInteligente.Infrastructure.Services;

public class ParqueoService : IParqueoService
{
    private readonly IUnitOfWork _uow;
    private readonly AppDbContext _context;
    private readonly ITarifaService _tarifaService;
    private readonly IParkingNotificationHub _hub;
    private readonly IFacturaPdfService _pdfService;

    public ParqueoService(IUnitOfWork uow, AppDbContext context, ITarifaService tarifaService, IParkingNotificationHub hub, IFacturaPdfService pdfService)
    {
        _uow = uow;
        _context = context;
        _tarifaService = tarifaService;
        _hub = hub;
        _pdfService = pdfService;
    }

    public async Task<IReadOnlyList<ParqueoDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = await _context.Parqueos.AsNoTracking()
            .Include(p => p.Vehiculo).Include(p => p.Espacio).Include(p => p.Usuario)
            .OrderByDescending(p => p.Entrada)
            .ToListAsync(cancellationToken);
        return await MapParqueosConImagenesAsync(list, cancellationToken);
    }

    public async Task<IReadOnlyList<ParqueoDto>> BuscarPorPlacaAsync(string placa, CancellationToken cancellationToken = default)
    {
        var normalizada = placa.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(normalizada))
            return await GetAllAsync(cancellationToken);

        var list = await _context.Parqueos.AsNoTracking()
            .Include(p => p.Vehiculo).Include(p => p.Espacio).Include(p => p.Usuario)
            .Where(p => p.Vehiculo != null && p.Vehiculo.Placa.Contains(normalizada))
            .OrderByDescending(p => p.Activo)
            .ThenByDescending(p => p.Entrada)
            .Take(100)
            .ToListAsync(cancellationToken);
        return await MapParqueosConImagenesAsync(list, cancellationToken);
    }

    private async Task<IReadOnlyList<ParqueoDto>> MapParqueosConImagenesAsync(
        List<Parqueo> list, CancellationToken cancellationToken)
    {
        var ids = list.Select(p => p.Id).ToList();
        var imagenes = await ParqueoImagenHelper.ObtenerImagenesPorParqueoIdsAsync(
            _context, ids, cancellationToken);
        var facturas = await _context.Facturas.AsNoTracking()
            .Where(f => f.ParqueoId != null && ids.Contains(f.ParqueoId.Value))
            .ToListAsync(cancellationToken);
        var facturaPorParqueo = facturas
            .GroupBy(f => f.ParqueoId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(f => f.FechaEmision).First());

        var result = new List<ParqueoDto>(list.Count);
        foreach (var p in list)
        {
            var (url, recorte) = imagenes.GetValueOrDefault(p.Id);
            facturaPorParqueo.TryGetValue(p.Id, out var fac);
            decimal? valorMostrar = null;
            var valorEnVivo = false;
            if (p.Activo && p.Vehiculo != null)
            {
                valorMostrar = await CalcularValorEstimadoAsync(p, cancellationToken);
                valorEnVivo = true;
            }

            result.Add(EntityMapper.ToParqueoDto(
                p, url, recorte, fac?.Id, fac?.Numero, fac?.PdfUrl, valorMostrar, valorEnVivo));
        }

        return result;
    }

    public async Task<IReadOnlyList<ParqueoValorActivoDto>> GetValoresActivosAsync(
        IReadOnlyList<int>? parqueoIds = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Parqueos.AsNoTracking()
            .Include(p => p.Vehiculo)
            .Where(p => p.Activo);

        if (parqueoIds is { Count: > 0 })
            query = query.Where(p => parqueoIds.Contains(p.Id));

        var activos = await query.ToListAsync(cancellationToken);
        var result = new List<ParqueoValorActivoDto>(activos.Count);
        foreach (var p in activos)
        {
            if (p.Vehiculo == null) continue;
            var minutos = Math.Max(0, (int)(DateTime.UtcNow - p.Entrada).TotalMinutes);
            var desglose = await _tarifaService.CalcularDesgloseAsync(
                p.Vehiculo.Tipo, minutos, p.UsuarioId, cancellationToken);
            result.Add(new ParqueoValorActivoDto(
                p.Id,
                desglose.Total,
                minutos,
                desglose.MembresiaActiva));
        }

        return result;
    }

    private async Task<decimal> CalcularValorEstimadoAsync(Parqueo p, CancellationToken cancellationToken)
    {
        var minutos = Math.Max(0, (int)(DateTime.UtcNow - p.Entrada).TotalMinutes);
        return await _tarifaService.CalcularTarifaAsync(
            p.Vehiculo!.Tipo, minutos, p.UsuarioId, cancellationToken);
    }

    public async Task<string?> GetFacturaPdfUrlPorParqueoAsync(int parqueoId, CancellationToken cancellationToken = default)
    {
        var factura = await _context.Facturas
            .Where(f => f.ParqueoId == parqueoId)
            .OrderByDescending(f => f.FechaEmision)
            .FirstOrDefaultAsync(cancellationToken);
        if (factura == null) return null;

        await _pdfService.GenerarAsync(factura.Id, cancellationToken);

        await _context.Entry(factura).ReloadAsync(cancellationToken);
        return factura.PdfUrl;
    }

    public async Task<ParqueoDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var p = await _context.Parqueos.Include(x => x.Vehiculo).Include(x => x.Espacio).Include(x => x.Usuario)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return p == null ? null : EntityMapper.ToParqueoDto(p);
    }

    public Task<ParqueoSalidaDetalleDto?> GetSalidaDetalleAsync(int parqueoId, CancellationToken cancellationToken = default)
        => ConstruirDetalleParqueoAsync(parqueoId, soloActivos: true, cancellationToken);

    public Task<ParqueoSalidaDetalleDto?> GetParqueoResumenAsync(int parqueoId, CancellationToken cancellationToken = default)
        => ConstruirDetalleParqueoAsync(parqueoId, soloActivos: false, cancellationToken);

    private async Task<ParqueoSalidaDetalleDto?> ConstruirDetalleParqueoAsync(
        int parqueoId, bool soloActivos, CancellationToken cancellationToken)
    {
        var parqueo = await _context.Parqueos.AsNoTracking()
            .Include(p => p.Vehiculo).ThenInclude(v => v!.Usuario)
            .Include(p => p.Espacio)
            .Include(p => p.Usuario)
            .FirstOrDefaultAsync(p => p.Id == parqueoId && (soloActivos ? p.Activo : !p.Activo), cancellationToken);
        if (parqueo?.Vehiculo == null || parqueo.Espacio == null) return null;

        var v = parqueo.Vehiculo;
        var cerrado = !parqueo.Activo;
        var minutos = cerrado
            ? parqueo.TiempoTotalMinutos ?? (int)((parqueo.Salida ?? parqueo.Entrada) - parqueo.Entrada).TotalMinutes
            : (int)(DateTime.UtcNow - parqueo.Entrada).TotalMinutes;

        var esOcasional = v.Usuario?.Email == AppUsers.VisitanteOcasionalEmail
            || parqueo.Usuario?.Email == AppUsers.VisitanteOcasionalEmail;
        var membresia = await _context.Membresias.AsNoTracking()
            .Include(m => m.TipoMembresia)
            .Where(m => m.UsuarioId == parqueo.UsuarioId && m.Activa && m.Fin >= DateTime.UtcNow)
            .OrderByDescending(m => m.Fin)
            .FirstOrDefaultAsync(cancellationToken);
        var membresiaActiva = membresia != null;
        var desglose = await _tarifaService.CalcularDesgloseAsync(v.Tipo, minutos, parqueo.UsuarioId, cancellationToken);
        var (imgUrl, imgRecorte) = await ParqueoImagenHelper.ObtenerImagenPlacaAsync(_context, parqueo.Id, cancellationToken);
        var tipoCliente = membresiaActiva ? "Membresía" : esOcasional ? "Ocasional" : "Cliente registrado";

        var monto = cerrado ? parqueo.ValorTotal : desglose.Total;
        desglose = AjustarDesgloseCerrado(desglose, cerrado, parqueo.ValorTotal, membresiaActiva);

        return new ParqueoSalidaDetalleDto(
            parqueo.Id,
            parqueo.EspacioId,
            parqueo.Espacio.Numero,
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
            monto,
            !cerrado && monto > 0 && !membresiaActiva,
            imgUrl,
            imgRecorte,
            desglose,
            cerrado && parqueo.Salida != null ? AppTime.FormatDateTime(parqueo.Salida.Value) : null,
            cerrado);
    }

    private static TarifaDesgloseDto AjustarDesgloseCerrado(
        TarifaDesgloseDto desglose, bool cerrado, decimal valorRegistrado, bool membresiaActiva)
    {
        if (!cerrado) return desglose;

        if (valorRegistrado == 0)
        {
            var nota = desglose.MembresiaActiva || membresiaActiva
                ? "Sin factura. El tiempo estacionado quedó cubierto por membresía (sin cargo)."
                : desglose.Total > 0
                    ? "Sin factura. Al cerrar no se registró cobro; el desglose muestra el valor de referencia por el tiempo."
                    : "Sin factura. No hubo monto a cobrar por el tiempo estacionado.";
            return desglose with { Total = 0, Nota = nota };
        }

        return desglose with
        {
            Total = valorRegistrado,
            Nota = "Monto cobrado al cerrar el parqueo."
        };
    }

    private static string FormatoTiempoEstadia(int minutos)
    {
        if (minutos < 60) return $"{minutos} min";
        var h = minutos / 60;
        var m = minutos % 60;
        return m > 0 ? $"{h} h {m} min" : $"{h} h";
    }

    public async Task<ParqueoDto> RegistrarEntradaAsync(EntradaParqueoViewModel model, string? usuarioId, CancellationToken cancellationToken = default)
    {
        var placa = model.Placa.ToUpperInvariant();
        var vehiculo = await ResolverVehiculoParaEntradaAsync(placa, model.VehiculoId, cancellationToken);

        var parqueoActivo = await _context.Parqueos.AnyAsync(p => p.VehiculoId == vehiculo.Id && p.Activo, cancellationToken);
        if (parqueoActivo)
            throw new InvalidOperationException($"El vehículo {vehiculo.Placa} ya tiene un parqueo activo.");

        var espacio = model.EspacioId.HasValue
            ? await _uow.Espacios.GetByIdAsync(model.EspacioId.Value, cancellationToken)
            : await _uow.Espacios.GetLibreAsync(cancellationToken);

        if (espacio == null || espacio.Estado != EstadoEspacio.Libre)
            throw new InvalidOperationException("No hay espacios disponibles.");

        var parqueo = new Parqueo
        {
            Entrada = DateTime.UtcNow,
            EspacioId = espacio.Id,
            VehiculoId = vehiculo.Id,
            UsuarioId = vehiculo.UsuarioId,
            Activo = true
        };
        espacio.Estado = EstadoEspacio.Ocupado;
        await _uow.Parqueos.AddAsync(parqueo, cancellationToken);
        await _uow.Espacios.UpdateAsync(espacio, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        await _context.Entry(parqueo).Reference(p => p.Vehiculo).LoadAsync(cancellationToken);
        await _context.Entry(parqueo).Reference(p => p.Espacio).LoadAsync(cancellationToken);
        await _context.Entry(parqueo).Reference(p => p.Usuario).LoadAsync(cancellationToken);

        var dto = EntityMapper.ToParqueoDto(parqueo);
        await _hub.NotifyParqueoRegistradoAsync(dto, cancellationToken);
        await _hub.NotifyEspacioActualizadoAsync(await EntityMapper.ToEspacioDtoAsync(espacio, _context, cancellationToken), cancellationToken);
        await _hub.NotifyDashboardActualizadoAsync(cancellationToken);
        return dto;
    }

    public async Task<ParqueoDto> RegistrarSalidaAsync(SalidaParqueoViewModel model, CancellationToken cancellationToken = default)
    {
        var parqueo = await _context.Parqueos
            .Include(p => p.Vehiculo).Include(p => p.Espacio).Include(p => p.Usuario)
            .FirstOrDefaultAsync(p => p.Id == model.ParqueoId && p.Activo, cancellationToken);
        if (parqueo == null) throw new InvalidOperationException("Parqueo no encontrado.");

        parqueo.Salida = DateTime.UtcNow;
        parqueo.TiempoTotalMinutos = (int)(parqueo.Salida.Value - parqueo.Entrada).TotalMinutes;
        parqueo.ValorTotal = await _tarifaService.CalcularTarifaAsync(parqueo.Vehiculo!.Tipo, parqueo.TiempoTotalMinutos.Value, parqueo.UsuarioId, cancellationToken);
        parqueo.Activo = false;

        var espacio = parqueo.Espacio!;
        espacio.Estado = EstadoEspacio.Libre;

        if (parqueo.ValorTotal > 0)
        {
            var referencia = await ReferenciaPagoHelper.GenerarUnicaAsync(_context.Pagos, cancellationToken);
            var pago = new Pago
            {
                Monto = parqueo.ValorTotal,
                Metodo = model.MetodoPago,
                UsuarioId = parqueo.UsuarioId,
                Referencia = referencia,
                Descripcion = $"Parqueo espacio {espacio.Numero} · placa {parqueo.Vehiculo!.Placa}",
                Fecha = DateTime.UtcNow
            };
            await _uow.Pagos.AddAsync(pago, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            var factura = new Factura
            {
                Numero = $"F-{DateTime.UtcNow:yyyyMMdd}-{pago.Id:D5}",
                PagoId = pago.Id,
                ParqueoId = parqueo.Id,
                Subtotal = parqueo.ValorTotal,
                Total = parqueo.ValorTotal,
                FechaEmision = DateTime.UtcNow
            };
            await _uow.Facturas.AddAsync(factura, cancellationToken);
            await _pdfService.GenerarAsync(factura.Id, cancellationToken);
        }

        await _uow.Parqueos.UpdateAsync(parqueo, cancellationToken);
        await _uow.Espacios.UpdateAsync(espacio, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        var dto = EntityMapper.ToParqueoDto(parqueo);
        await _hub.NotifyEspacioActualizadoAsync(await EntityMapper.ToEspacioDtoAsync(espacio, _context, cancellationToken), cancellationToken);
        await _hub.NotifyDashboardActualizadoAsync(cancellationToken);
        return dto;
    }

    public async Task<IReadOnlyList<ParqueoDto>> GetByUsuarioAsync(string usuarioId, CancellationToken cancellationToken = default)
    {
        var list = await _context.Parqueos.AsNoTracking()
            .Include(p => p.Vehiculo).Include(p => p.Espacio).Include(p => p.Usuario)
            .Where(p => p.UsuarioId == usuarioId)
            .OrderByDescending(p => p.Entrada)
            .ToListAsync(cancellationToken);
        return await MapParqueosConImagenesAsync(list, cancellationToken);
    }

    public async Task<ParqueoDto?> GetActivoPorPlacaAsync(string placa, CancellationToken cancellationToken = default)
    {
        var normalizada = placa.ToUpperInvariant();
        var parqueo = await _context.Parqueos.AsNoTracking()
            .Include(p => p.Vehiculo).Include(p => p.Espacio).Include(p => p.Usuario)
            .FirstOrDefaultAsync(p => p.Activo && p.Vehiculo!.Placa == normalizada, cancellationToken);
        return parqueo == null ? null : EntityMapper.ToParqueoDto(parqueo);
    }

    public async Task<SalidaParqueoPreviewDto?> PreviewSalidaPorPlacaAsync(string placa, CancellationToken cancellationToken = default)
    {
        var parqueo = await _context.Parqueos.AsNoTracking()
            .Include(p => p.Vehiculo)
            .FirstOrDefaultAsync(p => p.Activo && p.Vehiculo!.Placa == placa.ToUpperInvariant(), cancellationToken);
        if (parqueo == null) return null;

        var minutos = (int)(DateTime.UtcNow - parqueo.Entrada).TotalMinutes;
        var membresiaActiva = await TieneMembresiaActivaAsync(parqueo.UsuarioId, cancellationToken);
        var monto = await _tarifaService.CalcularTarifaAsync(parqueo.Vehiculo!.Tipo, minutos, parqueo.UsuarioId, cancellationToken);

        return new SalidaParqueoPreviewDto(parqueo.Id, monto, membresiaActiva, monto > 0, minutos);
    }

    public async Task<ParqueoDto> RegistrarSalidaPorPlacaAsync(string placa, MetodoPago metodo, bool confirmarPago = false, CancellationToken cancellationToken = default)
    {
        var preview = await PreviewSalidaPorPlacaAsync(placa, cancellationToken)
            ?? throw new InvalidOperationException($"No hay parqueo activo para la placa {placa.ToUpperInvariant()}.");

        if (preview.RequierePago && !confirmarPago)
            throw new InvalidOperationException($"Debe cancelar ${preview.Monto:N0} antes de salir. Confirme el pago para abrir la barrera.");

        return await RegistrarSalidaAsync(new SalidaParqueoViewModel { ParqueoId = preview.ParqueoId, MetodoPago = metodo }, cancellationToken);
    }

    private async Task<Vehiculo> ResolverVehiculoParaEntradaAsync(string placa, int? vehiculoId, CancellationToken cancellationToken)
    {
        if (vehiculoId.HasValue)
        {
            var porId = await _context.Vehiculos.Include(v => v.Usuario)
                .FirstOrDefaultAsync(v => v.Id == vehiculoId.Value, cancellationToken);
            if (porId != null) return porId;
        }

        var existente = await _context.Vehiculos.Include(v => v.Usuario)
            .FirstOrDefaultAsync(v => v.Placa == placa, cancellationToken);
        if (existente != null) return existente;

        var visitanteId = await ObtenerUsuarioVisitanteIdAsync(cancellationToken);
        var vehiculo = new Vehiculo
        {
            Placa = placa,
            Marca = "Visitante",
            Modelo = "Ocasional",
            Color = "N/A",
            Tipo = TipoVehiculo.Automovil,
            UsuarioId = visitanteId
        };
        await _uow.Vehiculos.AddAsync(vehiculo, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await _context.Entry(vehiculo).Reference(v => v.Usuario).LoadAsync(cancellationToken);
        return vehiculo;
    }

    private async Task<string> ObtenerUsuarioVisitanteIdAsync(CancellationToken cancellationToken)
    {
        var visitante = await _context.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == AppUsers.VisitanteOcasionalEmail, cancellationToken);
        if (visitante == null)
            throw new InvalidOperationException("Usuario visitante ocasional no configurado. Reinicie la aplicación para ejecutar el seeder.");
        return visitante.Id;
    }

    private async Task<bool> TieneMembresiaActivaAsync(string usuarioId, CancellationToken cancellationToken) =>
        await _context.Membresias.AnyAsync(m => m.UsuarioId == usuarioId && m.Activa && m.Fin >= DateTime.UtcNow, cancellationToken);
}
