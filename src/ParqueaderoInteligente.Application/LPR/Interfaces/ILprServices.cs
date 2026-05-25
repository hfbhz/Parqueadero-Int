using ParqueaderoInteligente.Application.LPR.DTOs;
using ParqueaderoInteligente.Application.LPR.ViewModels;
using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Application.LPR.Interfaces;

public interface ILprCameraService
{
    Task<IReadOnlyList<LprCameraDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<LprCameraDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<LprCameraDto?> GetDefaultAsync(CancellationToken cancellationToken = default);
    Task<LprCameraDto> CreateAsync(LprCameraFormViewModel model, CancellationToken cancellationToken = default);
    Task UpdateAsync(LprCameraFormViewModel model, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task SetEstadoAsync(int id, EstadoCamaraLpr estado, CancellationToken cancellationToken = default);
}

public interface ILprRecognitionEngine
{
    Task<LprEngineHealthDto> GetHealthAsync(CancellationToken cancellationToken = default);
    Task<LprRecognitionResultDto> RecognizeAsync(Stream image, CancellationToken cancellationToken = default);
}

public interface ILprAccessService
{
    Task<LprScanResultDto> ProcessScanAsync(
        LprScanRequestDto request,
        Stream? imagenOriginal,
        Stream? imagenRecorte,
        string? operadorId,
        CancellationToken cancellationToken = default);
}

public interface ILprDetectionService
{
    Task<IReadOnlyList<PlateDetectionDto>> GetRecentAsync(int count, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PlateDetectionDto>> GetHistoryAsync(DateTime? desde, DateTime? hasta, CancellationToken cancellationToken = default);
    Task<PlateDetectionDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface ILprDashboardService
{
    Task<LprDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default);
}

public interface ILprLogService
{
    Task LogAsync(NivelLogLpr nivel, string mensaje, string? detalle = null, int? cameraId = null, int? detectionId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LprLogDto>> GetRecentAsync(int count, CancellationToken cancellationToken = default);
}

public interface ILprNotificationHub
{
    Task NotifyPlateDetectedAsync(PlateDetectionDto deteccion, CancellationToken cancellationToken = default);
    Task NotifyDashboardUpdatedAsync(LprDashboardDto dashboard, CancellationToken cancellationToken = default);
    Task NotifyCameraStatusAsync(LprCameraDto camera, CancellationToken cancellationToken = default);
}

public class LprOptions
{
    public const string SectionName = "LprEngine";
    public string BaseUrl { get; set; } = "http://127.0.0.1:8090";
    public int TimeoutSeconds { get; set; } = 30;
    public string UploadPath { get; set; } = "uploads/plates";
    public int NextPlateWaitSeconds { get; set; } = 6;
    public int RecognitionPasses { get; set; } = 3;
}
