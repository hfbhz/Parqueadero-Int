using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Domain.Entities.Lpr;

public class LprCamera
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public TipoCamaraLpr Tipo { get; set; }
    public string? Url { get; set; }
    public string? RtspUrl { get; set; }
    public string Ubicacion { get; set; } = string.Empty;
    public bool Activa { get; set; } = true;
    public bool EsPredeterminada { get; set; }
    public EstadoCamaraLpr Estado { get; set; } = EstadoCamaraLpr.Desconectada;
    public ModoOperacionLpr ModoOperacion { get; set; } = ModoOperacionLpr.Automatico;
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public DateTime? UltimaConexion { get; set; }

    public ICollection<PlateDetection> Detecciones { get; set; } = new List<PlateDetection>();
}
