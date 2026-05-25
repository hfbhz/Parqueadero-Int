using Microsoft.AspNetCore.Identity;

namespace ParqueaderoInteligente.Domain.Entities;

public class ApplicationUser : IdentityUser
{
    public string Nombre { get; set; } = string.Empty;
    public string Documento { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string? Direccion { get; set; }
    public string? FotoUrl { get; set; }
    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;
    public bool Activo { get; set; } = true;

    public ICollection<Vehiculo> Vehiculos { get; set; } = [];
    public ICollection<Parqueo> Parqueos { get; set; } = [];
    public ICollection<Reserva> Reservas { get; set; } = [];
    public ICollection<Membresia> Membresias { get; set; } = [];
    public ICollection<Pago> Pagos { get; set; } = [];
    public ICollection<HistorialAcceso> HistorialAccesos { get; set; } = [];
    public ICollection<Notificacion> Notificaciones { get; set; } = [];
    public ICollection<Lavado> LavadosAsignados { get; set; } = [];
}
