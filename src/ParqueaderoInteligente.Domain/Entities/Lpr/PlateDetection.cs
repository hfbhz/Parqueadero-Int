using ParqueaderoInteligente.Domain.Entities;
using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Domain.Entities.Lpr;

public class PlateDetection
{
    public int Id { get; set; }
    public string PlacaDetectada { get; set; } = string.Empty;
    public decimal Confianza { get; set; }
    public TipoCaptura TipoOperacion { get; set; }
    public int CameraId { get; set; }
    public string? UsuarioId { get; set; }
    public int? VehiculoId { get; set; }
    public int? ParqueoId { get; set; }
    public bool Exitoso { get; set; }
    public string? Mensaje { get; set; }
    public int TiempoProcesoMs { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;

    public LprCamera Camera { get; set; } = null!;
    public ApplicationUser? Usuario { get; set; }
    public Vehiculo? Vehiculo { get; set; }
    public Parqueo? Parqueo { get; set; }
    public ICollection<PlateImage> Imagenes { get; set; } = new List<PlateImage>();
    public ICollection<LprLog> Logs { get; set; } = new List<LprLog>();
}
