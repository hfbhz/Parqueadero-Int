using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Domain.Entities.Lpr;

public class LprLog
{
    public int Id { get; set; }
    public int? PlateDetectionId { get; set; }
    public int? CameraId { get; set; }
    public NivelLogLpr Nivel { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public string? Detalle { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;

    public PlateDetection? Deteccion { get; set; }
    public LprCamera? Camera { get; set; }
}
