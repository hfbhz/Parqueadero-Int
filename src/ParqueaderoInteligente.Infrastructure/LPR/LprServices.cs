using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ParqueaderoInteligente.Application.DTOs;
using ParqueaderoInteligente.Application.Helpers;
using ParqueaderoInteligente.Application.Interfaces;
using ParqueaderoInteligente.Application.LPR.DTOs;
using ParqueaderoInteligente.Application.LPR.Interfaces;
using ParqueaderoInteligente.Application.LPR.ViewModels;
using ParqueaderoInteligente.Application.ViewModels;
using ParqueaderoInteligente.Domain.Entities.Lpr;
using ParqueaderoInteligente.Domain.Constants;
using ParqueaderoInteligente.Domain.Enums;
using ParqueaderoInteligente.Infrastructure.Data;
using ParqueaderoInteligente.Infrastructure.Mapping;

namespace ParqueaderoInteligente.Infrastructure.LPR;

public class LprRecognitionEngineClient : ILprRecognitionEngine
{
    private readonly HttpClient _http;
    private readonly LprOptions _options;
    private readonly ILprLogService _logs;
    private readonly ILogger<LprRecognitionEngineClient> _logger;

    public LprRecognitionEngineClient(
        HttpClient http,
        IOptions<LprOptions> options,
        ILprLogService logs,
        ILogger<LprRecognitionEngineClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logs = logs;
        _logger = logger;
    }

    public async Task<LprEngineHealthDto> GetHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _http.GetAsync("/health", cancellationToken);
            if (!response.IsSuccessStatusCode)
                return new LprEngineHealthDto(false, "?", "Motor LPR no disponible");

            var data = await response.Content.ReadFromJsonAsync<EngineHealthResponse>(cancellationToken);
            return new LprEngineHealthDto(true, data?.Version ?? "1.0", data?.Message ?? "OK");
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Motor LPR no disponible en {Url}", _options.BaseUrl);
            return new LprEngineHealthDto(false, "?", ex.Message);
        }
    }

    public async Task<LprRecognitionResultDto> RecognizeAsync(Stream image, CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            using var content = new MultipartFormDataContent();
            var streamContent = new StreamContent(image);
            streamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
            content.Add(streamContent, "image", "plate.jpg");

            var response = await _http.PostAsync("/recognize", content, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                await _logs.LogAsync(NivelLogLpr.Warning, "OCR falló", body, cancellationToken: cancellationToken);
                return new LprRecognitionResultDto(false, null, 0, null, null, (int)sw.ElapsedMilliseconds, body);
            }

            var result = JsonSerializer.Deserialize<EngineRecognizeResponse>(body, JsonOptions);
            var placa = PlacaNormalizer.Normalizar(result?.Plate) ?? PlacaNormalizer.ExtraerDeTextoOcr(result?.RawText);
            var confianza = result?.Confidence ?? 0m;

            return new LprRecognitionResultDto(
                placa != null,
                placa,
                confianza,
                result?.RawText,
                result?.CropBase64,
                (int)sw.ElapsedMilliseconds,
                placa == null ? "No se detectó placa válida" : null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al reconocer placa");
            await _logs.LogAsync(NivelLogLpr.Error, "Error motor OCR", ex.Message, cancellationToken: cancellationToken);
            return new LprRecognitionResultDto(false, null, 0, null, null, (int)sw.ElapsedMilliseconds, ex.Message);
        }
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private sealed class EngineHealthResponse
    {
        public string? Version { get; set; }
        public string? Message { get; set; }
    }

    private sealed class EngineRecognizeResponse
    {
        public string? Plate { get; set; }
        public string? RawText { get; set; }
        public decimal Confidence { get; set; }
        public string? CropBase64 { get; set; }
    }
}

public class LprCameraService : ILprCameraService
{
    private readonly AppDbContext _context;

    public LprCameraService(AppDbContext context) => _context = context;

    public async Task<IReadOnlyList<LprCameraDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = await _context.LprCameras.AsNoTracking()
            .OrderByDescending(c => c.EsPredeterminada).ThenBy(c => c.Nombre)
            .ToListAsync(cancellationToken);
        return list.Select(LprMapper.ToCameraDto).ToList();
    }

    public async Task<LprCameraDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var c = await _context.LprCameras.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return c == null ? null : LprMapper.ToCameraDto(c);
    }

    public async Task<LprCameraDto?> GetDefaultAsync(CancellationToken cancellationToken = default)
    {
        var c = await _context.LprCameras.AsNoTracking()
            .Where(x => x.Activa)
            .OrderByDescending(x => x.EsPredeterminada)
            .FirstOrDefaultAsync(cancellationToken);
        return c == null ? null : LprMapper.ToCameraDto(c);
    }

    public async Task<LprCameraDto> CreateAsync(LprCameraFormViewModel model, CancellationToken cancellationToken = default)
    {
        if (model.EsPredeterminada)
            await ClearDefaultFlagAsync(cancellationToken);

        var entity = new LprCamera
        {
            Nombre = model.Nombre.Trim(),
            Tipo = model.Tipo,
            Url = model.Url?.Trim(),
            RtspUrl = model.Tipo == TipoCamaraLpr.Rtsp ? model.RtspUrl?.Trim() : null,
            Ubicacion = model.Ubicacion.Trim(),
            Activa = model.Activa,
            EsPredeterminada = model.EsPredeterminada,
            ModoOperacion = model.ModoOperacion,
            Estado = EstadoCamaraLpr.Desconectada,
            FechaCreacion = DateTime.UtcNow
        };

        _context.LprCameras.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return LprMapper.ToCameraDto(entity);
    }

    public async Task UpdateAsync(LprCameraFormViewModel model, CancellationToken cancellationToken = default)
    {
        var entity = await _context.LprCameras.FindAsync([model.Id], cancellationToken)
            ?? throw new InvalidOperationException("Cámara no encontrada");

        if (model.EsPredeterminada && !entity.EsPredeterminada)
            await ClearDefaultFlagAsync(cancellationToken);

        entity.Nombre = model.Nombre.Trim();
        entity.Tipo = model.Tipo;
        entity.Url = model.Url?.Trim();
        entity.RtspUrl = model.Tipo == TipoCamaraLpr.Rtsp ? model.RtspUrl?.Trim() : null;
        entity.Ubicacion = model.Ubicacion.Trim();
        entity.Activa = model.Activa;
        entity.EsPredeterminada = model.EsPredeterminada;
        entity.ModoOperacion = model.ModoOperacion;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.LprCameras.FindAsync([id], cancellationToken)
            ?? throw new InvalidOperationException("Cámara no encontrada");

        if (await _context.PlateDetections.AnyAsync(d => d.CameraId == id, cancellationToken))
            throw new InvalidOperationException("No se puede eliminar: tiene detecciones asociadas.");

        _context.LprCameras.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task SetEstadoAsync(int id, EstadoCamaraLpr estado, CancellationToken cancellationToken = default)
    {
        var entity = await _context.LprCameras.FindAsync([id], cancellationToken)
            ?? throw new InvalidOperationException("Cámara no encontrada");
        entity.Estado = estado;
        entity.UltimaConexion = estado == EstadoCamaraLpr.Conectada ? DateTime.UtcNow : entity.UltimaConexion;
        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task ClearDefaultFlagAsync(CancellationToken cancellationToken)
    {
        await _context.LprCameras.Where(c => c.EsPredeterminada)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.EsPredeterminada, false), cancellationToken);
    }
}

public class LprLogService : ILprLogService
{
    private readonly AppDbContext _context;

    public LprLogService(AppDbContext context) => _context = context;

    public async Task LogAsync(NivelLogLpr nivel, string mensaje, string? detalle = null, int? cameraId = null, int? detectionId = null, CancellationToken cancellationToken = default)
    {
        _context.LprLogs.Add(new LprLog
        {
            Nivel = nivel,
            Mensaje = mensaje,
            Detalle = detalle,
            CameraId = cameraId,
            PlateDetectionId = detectionId,
            Fecha = DateTime.UtcNow
        });
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LprLogDto>> GetRecentAsync(int count, CancellationToken cancellationToken = default)
    {
        var list = await _context.LprLogs.AsNoTracking()
            .OrderByDescending(l => l.Fecha)
            .Take(count)
            .ToListAsync(cancellationToken);
        return list.Select(LprMapper.ToLogDto).ToList();
    }
}

public class LprDetectionService : ILprDetectionService
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _env;

    public LprDetectionService(AppDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    public async Task<IReadOnlyList<PlateDetectionDto>> GetRecentAsync(int count, CancellationToken cancellationToken = default)
    {
        var list = await QueryWithIncludes()
            .OrderByDescending(d => d.Fecha)
            .Take(count)
            .ToListAsync(cancellationToken);
        return await MapDetectionsAsync(list, cancellationToken);
    }

    public async Task<IReadOnlyList<PlateDetectionDto>> GetHistoryAsync(DateTime? desde, DateTime? hasta, CancellationToken cancellationToken = default)
    {
        var q = QueryWithIncludes();
        if (desde.HasValue) q = q.Where(d => d.Fecha >= desde.Value);
        if (hasta.HasValue) q = q.Where(d => d.Fecha <= hasta.Value);
        var list = await q.OrderByDescending(d => d.Fecha).ToListAsync(cancellationToken);
        return await MapDetectionsAsync(list, cancellationToken);
    }

    public async Task<PlateDetectionDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var d = await QueryWithIncludes().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (d == null) return null;
        var mapped = await MapDetectionsAsync([d], cancellationToken);
        return mapped[0];
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.PlateDetections.Include(d => d.Imagenes).FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("Detección no encontrada");

        foreach (var img in entity.Imagenes)
            DeleteImageFile(img.RutaImagen);

        _context.PlateDetections.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<PlateDetectionDto>> MapDetectionsAsync(
        List<PlateDetection> list, CancellationToken cancellationToken)
    {
        if (list.Count == 0) return [];

        var placas = list.Select(d => d.PlacaDetectada).Where(p => !string.IsNullOrWhiteSpace(p)).Distinct().ToList();
        var espacioPorPlaca = placas.Count == 0
            ? new Dictionary<string, int>()
            : await _context.Parqueos.AsNoTracking()
                .Where(p => p.Activo && p.Vehiculo != null && placas.Contains(p.Vehiculo.Placa))
                .Select(p => new { p.Vehiculo!.Placa, p.EspacioId })
                .ToDictionaryAsync(x => x.Placa, x => x.EspacioId, cancellationToken);

        return list
            .Select(d => LprMapper.ToDetectionDto(
                d,
                espacioPorPlaca.TryGetValue(d.PlacaDetectada, out var espacioId) ? espacioId : null))
            .ToList();
    }

    private IQueryable<PlateDetection> QueryWithIncludes() =>
        _context.PlateDetections.AsNoTracking()
            .Include(d => d.Camera)
            .Include(d => d.Usuario)
            .Include(d => d.Vehiculo)
            .Include(d => d.Imagenes);

    private void DeleteImageFile(string ruta)
    {
        if (string.IsNullOrWhiteSpace(ruta) || !ruta.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            return;
        var path = Path.Combine(_env.WebRootPath, ruta.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(path)) File.Delete(path);
    }
}

public class LprDashboardService : ILprDashboardService
{
    private readonly AppDbContext _context;
    private readonly ILprCameraService _cameras;
    private readonly ILprDetectionService _detections;
    private readonly ILprLogService _logs;
    private readonly ILprRecognitionEngine _engine;

    public LprDashboardService(
        AppDbContext context,
        ILprCameraService cameras,
        ILprDetectionService detections,
        ILprLogService logs,
        ILprRecognitionEngine engine)
    {
        _context = context;
        _cameras = cameras;
        _detections = detections;
        _logs = logs;
        _engine = engine;
    }

    public async Task<LprDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var hoy = DateTime.UtcNow.Date;
        var deteccionesHoy = await _context.PlateDetections.CountAsync(d => d.Fecha >= hoy, cancellationToken);
        var entradasHoy = await _context.PlateDetections.CountAsync(d => d.Fecha >= hoy && d.TipoOperacion == TipoCaptura.Entrada && d.Exitoso, cancellationToken);
        var salidasHoy = await _context.PlateDetections.CountAsync(d => d.Fecha >= hoy && d.TipoOperacion == TipoCaptura.Salida && d.Exitoso, cancellationToken);
        var precision = await _context.PlateDetections.Where(d => d.Fecha >= hoy && d.Exitoso)
            .AverageAsync(d => (double?)d.Confianza, cancellationToken) ?? 0;

        var health = await _engine.GetHealthAsync(cancellationToken);

        return new LprDashboardDto(
            await _cameras.GetDefaultAsync(cancellationToken),
            deteccionesHoy,
            entradasHoy,
            salidasHoy,
            (decimal)precision,
            health.Disponible,
            health.Disponible ? $"Motor {health.Version} — {health.Mensaje}" : health.Mensaje,
            await _detections.GetRecentAsync(10, cancellationToken),
            await _logs.GetRecentAsync(15, cancellationToken));
    }
}

public class LprAccessService : ILprAccessService
{
    private readonly AppDbContext _context;
    private readonly IParqueoService _parqueoService;
    private readonly ILprRecognitionEngine _engine;
    private readonly ILprLogService _logs;
    private readonly ILprNotificationHub _hub;
    private readonly IParkingNotificationHub _parkingHub;
    private readonly IWebHostEnvironment _env;
    private readonly LprOptions _options;

    public LprAccessService(
        AppDbContext context,
        IParqueoService parqueoService,
        ILprRecognitionEngine engine,
        ILprLogService logs,
        ILprNotificationHub hub,
        IParkingNotificationHub parkingHub,
        IWebHostEnvironment env,
        IOptions<LprOptions> options)
    {
        _context = context;
        _parqueoService = parqueoService;
        _engine = engine;
        _logs = logs;
        _hub = hub;
        _parkingHub = parkingHub;
        _env = env;
        _options = options.Value;
    }

    public async Task<LprScanResultDto> ProcessScanAsync(
        LprScanRequestDto request,
        Stream? imagenOriginal,
        Stream? imagenRecorte,
        string? operadorId,
        CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        var camera = await _context.LprCameras.FindAsync([request.CameraId], cancellationToken)
            ?? throw new InvalidOperationException("Cámara no encontrada");

        var tipo = ResolveTipoOperacion(request, camera);
        LprRecognitionResultDto? ocr = null;
        string? placa = PlacaNormalizer.Normalizar(request.PlacaManual);
        decimal confianza = NormalizeConfidence(request.ConfianzaOcr);

        if (imagenOriginal != null && imagenOriginal.CanSeek)
            imagenOriginal.Position = 0;

        // Si el cliente ya envió placa (Tesseract en navegador), no exigir motor Python.
        if (imagenOriginal != null && string.IsNullOrWhiteSpace(placa))
        {
            ocr = await _engine.RecognizeAsync(imagenOriginal, cancellationToken);
            if (ocr.Exito && ocr.Placa != null && (placa == null || ocr.Confianza > confianza))
            {
                placa = ocr.Placa;
                confianza = ocr.Confianza;
            }
        }

        if (string.IsNullOrWhiteSpace(placa))
            return await FailAsync("No se detectó una placa válida (ABC123 o XYZ12A).", camera.Id, tipo, sw, cancellationToken);

        var vehicleInfo = await GetVehicleInfoAsync(placa, cancellationToken);

        try
        {
            ParqueoDto? parqueo = null;
            string mensaje;

            if (tipo == TipoCaptura.Entrada)
            {
                if (vehicleInfo.ParqueoActivo)
                    return await FailAsync($"Vehículo ya dentro (espacio {vehicleInfo.EspacioActual}).", camera.Id, tipo, sw, cancellationToken, vehicleInfo);

                parqueo = await _parqueoService.RegistrarEntradaAsync(new EntradaParqueoViewModel { Placa = placa }, operadorId, cancellationToken);
                mensaje = vehicleInfo.MembresiaActiva
                    ? $"Entrada — espacio {parqueo.Espacio} · {vehicleInfo.TipoMembresia}."
                    : $"Entrada — espacio {parqueo.Espacio} · usuario ocasional (pago al salir).";
            }
            else
            {
                if (!vehicleInfo.ParqueoActivo)
                    return await FailAsync("No hay parqueo activo.", camera.Id, tipo, sw, cancellationToken, vehicleInfo);

                var preview = await _parqueoService.PreviewSalidaPorPlacaAsync(placa, cancellationToken);
                if (preview != null && preview.RequierePago && !request.ConfirmarPago)
                {
                    vehicleInfo = vehicleInfo with { MontoPendienteSalida = preview.Monto, EsUsuarioOcasional = true };
                    return new LprScanResultDto(
                        false,
                        $"Debe cancelar ${preview.Monto:N0} antes de salir. Confirme el pago para abrir la barrera.",
                        null,
                        vehicleInfo,
                        preview.ParqueoId,
                        null,
                        true,
                        preview.Monto);
                }

                parqueo = await _parqueoService.RegistrarSalidaPorPlacaAsync(
                    placa, request.MetodoPagoSalida, request.ConfirmarPago || preview?.RequierePago != true, cancellationToken);
                mensaje = preview?.RequierePago == true
                    ? $"Salida registrada — pago ${parqueo.ValorTotal:N0} confirmado."
                    : $"Salida registrada — membresía activa.";
            }

            vehicleInfo = await GetVehicleInfoAsync(placa, cancellationToken) ?? vehicleInfo;

            if (imagenOriginal != null && imagenOriginal.CanSeek)
                imagenOriginal.Position = 0;

            var rutaOriginal = imagenOriginal != null
                ? await SaveImageAsync(imagenOriginal, "original")
                : "/images/no-image.png";

            string? rutaRecorte = null;
            if (imagenRecorte != null)
                rutaRecorte = await SaveImageAsync(imagenRecorte, "crop");
            else if (!string.IsNullOrWhiteSpace(ocr?.RutaRecorteBase64))
                rutaRecorte = await SaveBase64ImageAsync(ocr.RutaRecorteBase64, "crop");

            var vehiculo = await _context.Vehiculos.AsNoTracking().FirstOrDefaultAsync(v => v.Placa == placa, cancellationToken);

            var detection = new PlateDetection
            {
                PlacaDetectada = placa,
                Confianza = confianza,
                TipoOperacion = tipo,
                CameraId = camera.Id,
                UsuarioId = vehiculo?.UsuarioId,
                VehiculoId = vehiculo?.Id,
                ParqueoId = parqueo.Id,
                Exitoso = true,
                Mensaje = mensaje,
                TiempoProcesoMs = (int)sw.ElapsedMilliseconds,
                Fecha = DateTime.UtcNow,
                Imagenes =
                {
                    new PlateImage { RutaImagen = rutaOriginal, EsOriginal = true, Fecha = DateTime.UtcNow }
                }
            };

            if (!string.IsNullOrWhiteSpace(rutaRecorte))
                detection.Imagenes.Add(new PlateImage { RutaImagen = rutaOriginal, RutaRecorte = rutaRecorte, EsOriginal = false, Fecha = DateTime.UtcNow });

            _context.PlateDetections.Add(detection);
            camera.Estado = EstadoCamaraLpr.Conectada;
            camera.UltimaConexion = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            await _logs.LogAsync(NivelLogLpr.Info, mensaje, placa, camera.Id, detection.Id, cancellationToken);

            var dto = await LoadDetectionDtoAsync(detection.Id, cancellationToken);
            if (dto != null)
            {
                await _hub.NotifyPlateDetectedAsync(dto, cancellationToken);
                await _parkingHub.NotifyDashboardActualizadoAsync(cancellationToken);
                if (parqueo != null)
                    await _parkingHub.NotifyParqueoRegistradoAsync(parqueo, cancellationToken);
            }

            return new LprScanResultDto(true, mensaje, dto, vehicleInfo, parqueo.Id, parqueo.ValorTotal);
        }
        catch (InvalidOperationException ex)
        {
            return await FailAsync(ex.Message, camera.Id, tipo, sw, cancellationToken, vehicleInfo);
        }
    }

    private static TipoCaptura ResolveTipoOperacion(LprScanRequestDto request, LprCamera camera) =>
        request.TipoOperacion ?? camera.ModoOperacion switch
        {
            ModoOperacionLpr.Entrada => TipoCaptura.Entrada,
            ModoOperacionLpr.Salida => TipoCaptura.Salida,
            _ => TipoCaptura.Entrada
        };

    private static decimal NormalizeConfidence(decimal? value)
    {
        if (!value.HasValue) return 0m;
        return value.Value > 1m ? Math.Clamp(value.Value / 100m, 0m, 1m) : Math.Clamp(value.Value, 0m, 1m);
    }

    private async Task<LprVehicleInfoDto> GetVehicleInfoAsync(string placa, CancellationToken cancellationToken)
    {
        var vehiculo = await _context.Vehiculos.AsNoTracking()
            .Include(v => v.Usuario)
            .FirstOrDefaultAsync(v => v.Placa == placa, cancellationToken);

        var parqueo = await _parqueoService.GetActivoPorPlacaAsync(placa, cancellationToken);

        if (vehiculo == null)
        {
            return new LprVehicleInfoDto(
                placa, false, true, AppUsers.VisitanteOcasionalNombre, "Placa no registrada — ingreso ocasional",
                false, null, parqueo != null, parqueo?.Espacio, true, null);
        }

        var membresia = await _context.Membresias.AsNoTracking()
            .Include(m => m.TipoMembresia)
            .Where(m => m.UsuarioId == vehiculo.UsuarioId && m.Activa && m.Fin >= DateTime.UtcNow)
            .OrderByDescending(m => m.Fin)
            .FirstOrDefaultAsync(cancellationToken);

        var membresiaActiva = membresia != null;
        var esOcasional = !membresiaActiva;
        decimal? montoPendiente = null;

        if (parqueo != null && esOcasional)
        {
            var preview = await _parqueoService.PreviewSalidaPorPlacaAsync(placa, cancellationToken);
            montoPendiente = preview?.Monto;
        }

        var esVisitante = vehiculo.Usuario?.Email == AppUsers.VisitanteOcasionalEmail;

        return new LprVehicleInfoDto(
            placa,
            !esVisitante,
            vehiculo.Usuario?.Activo ?? true,
            esVisitante ? AppUsers.VisitanteOcasionalNombre : vehiculo.Usuario?.Nombre,
            esVisitante ? "Vehículo ocasional" : $"{vehiculo.Marca} {vehiculo.Modelo} ({vehiculo.Color})",
            membresiaActiva,
            membresia?.TipoMembresia?.Nombre,
            parqueo != null,
            parqueo?.Espacio,
            esOcasional,
            montoPendiente);
    }

    private async Task<LprScanResultDto> FailAsync(
        string mensaje, int cameraId, TipoCaptura tipo, Stopwatch sw,
        CancellationToken cancellationToken, LprVehicleInfoDto? vehicleInfo = null)
    {
        await _logs.LogAsync(NivelLogLpr.Warning, mensaje, null, cameraId, cancellationToken: cancellationToken);
        return new LprScanResultDto(false, mensaje, null, vehicleInfo, null, null);
    }

    private async Task<string> SaveImageAsync(Stream stream, string prefix)
    {
        var dir = Path.Combine(_env.WebRootPath, _options.UploadPath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(dir);
        var fileName = $"{prefix}_{Guid.NewGuid():N}.jpg";
        var fullPath = Path.Combine(dir, fileName);
        await using var fs = File.Create(fullPath);
        if (stream.CanSeek) stream.Position = 0;
        await stream.CopyToAsync(fs);
        return $"/{_options.UploadPath}/{fileName}".Replace('\\', '/');
    }

    private async Task<string> SaveBase64ImageAsync(string base64, string prefix)
    {
        var data = base64.Contains(',') ? base64.Split(',')[1] : base64;
        var bytes = Convert.FromBase64String(data);
        var dir = Path.Combine(_env.WebRootPath, _options.UploadPath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(dir);
        var fileName = $"{prefix}_{Guid.NewGuid():N}.jpg";
        await File.WriteAllBytesAsync(Path.Combine(dir, fileName), bytes);
        return $"/{_options.UploadPath}/{fileName}".Replace('\\', '/');
    }

    private async Task<PlateDetectionDto?> LoadDetectionDtoAsync(int id, CancellationToken cancellationToken)
    {
        var d = await _context.PlateDetections.AsNoTracking()
            .Include(x => x.Camera)
            .Include(x => x.Usuario)
            .Include(x => x.Vehiculo)
            .Include(x => x.Imagenes)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return d == null ? null : LprMapper.ToDetectionDto(d);
    }
}
