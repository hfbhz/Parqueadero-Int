using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Domain.Entities;

public class Tarifa
{
    public int Id { get; set; }
    public TipoVehiculo TipoVehiculo { get; set; }
    public decimal PrecioHora { get; set; }
    public decimal PrecioMinimo { get; set; }
    public bool Activa { get; set; } = true;
}
