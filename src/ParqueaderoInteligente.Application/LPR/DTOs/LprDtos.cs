using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Application.LPR.DTOs;

public record LprCameraDto(
    int Id,
    string Nombre,
    TipoCamaraLpr Tipo,
    string? Url,
    string? RtspUrl,
    string Ubicacion,
    bool Activa,
    bool EsPredeterminada,
    EstadoCamaraLpr Estado,
    ModoOperacionLpr ModoOperacion,
    DateTime FechaCreacion,
    DateTime? UltimaConexion);

public record PlateImageDto(
    int Id,
    string RutaImagen,
    string? RutaRecorte,
    bool EsOriginal,
    DateTime Fecha);

public record PlateDetectionDto(
    int Id,
    string PlacaDetectada,
    decimal Confianza,
    TipoCaptura TipoOperacion,
    int CameraId,
    string NombreCamara,
    string UbicacionCamara,
    string? UsuarioNombre,
    string? VehiculoDescripcion,
    int? ParqueoId,
    bool Exitoso,
    string? Mensaje,
    int TiempoProcesoMs,
    DateTime Fecha,
    IReadOnlyList<PlateImageDto> Imagenes,
    int? EspacioIdActivo = null);

public record LprLogDto(
    int Id,
    int? PlateDetectionId,
    int? CameraId,
    NivelLogLpr Nivel,
    string Mensaje,
    string? Detalle,
    DateTime Fecha);

public record LprRecognitionResultDto(
    bool Exito,
    string? Placa,
    decimal Confianza,
    string? TextoCrudo,
    string? RutaRecorteBase64,
    int TiempoProcesoMs,
    string? MensajeError);

public record LprScanRequestDto(
    int CameraId,
    TipoCaptura? TipoOperacion,
    string? PlacaManual,
    decimal? ConfianzaOcr,
    MetodoPago MetodoPagoSalida = MetodoPago.Efectivo,
    bool ConfirmarPago = false);

public record LprScanResultDto(
    bool Exito,
    string Mensaje,
    PlateDetectionDto? Deteccion,
    LprVehicleInfoDto? VehiculoInfo,
    int? ParqueoId,
    decimal? ValorCobrado,
    bool RequiereConfirmacionPago = false,
    decimal? MontoPendiente = null);

public record LprVehicleInfoDto(
    string Placa,
    bool VehiculoRegistrado,
    bool UsuarioActivo,
    string? UsuarioNombre,
    string? VehiculoDescripcion,
    bool MembresiaActiva,
    string? TipoMembresia,
    bool ParqueoActivo,
    string? EspacioActual,
    bool EsUsuarioOcasional = false,
    decimal? MontoPendienteSalida = null);

public record LprDashboardDto(
    LprCameraDto? CamaraActiva,
    int DeteccionesHoy,
    int EntradasHoy,
    int SalidasHoy,
    decimal PrecisionPromedio,
    bool MotorDisponible,
    string MotorEstado,
    IReadOnlyList<PlateDetectionDto> UltimasDetecciones,
    IReadOnlyList<LprLogDto> UltimosLogs);

public record LprEngineHealthDto(
    bool Disponible,
    string Version,
    string Mensaje);
