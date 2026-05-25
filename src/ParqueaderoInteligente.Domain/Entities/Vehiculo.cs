using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Domain.Entities;

public class Vehiculo
{
    public int Id { get; set; }
    public string Placa { get; set; } = string.Empty;
    public string Marca { get; set; } = string.Empty;
    public string Modelo { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public TipoVehiculo Tipo { get; set; }
    /// <summary>Foto de la licencia de tránsito, ruta web.</summary>
    public string? FotoUrl { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public ApplicationUser? Usuario { get; set; }

    public ICollection<Parqueo> Parqueos { get; set; } = [];
    public ICollection<Reserva> Reservas { get; set; } = [];
    public ICollection<Lavado> Lavados { get; set; } = [];
}
