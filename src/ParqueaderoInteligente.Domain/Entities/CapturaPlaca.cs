using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Domain.Entities;

public class CapturaPlaca
{
    public int Id { get; set; }
    public string ImagenUrl { get; set; } = string.Empty;
    public string? PlacaDetectada { get; set; }
    public decimal Confianza { get; set; }
    public TipoCaptura TipoCaptura { get; set; }
    public bool Procesada { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
    public int? ParqueoId { get; set; }
    public Parqueo? Parqueo { get; set; }
}
