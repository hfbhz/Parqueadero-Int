using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Domain.Entities;

public class Reserva
{
    public int Id { get; set; }
    public DateTime Inicio { get; set; }
    public DateTime Fin { get; set; }
    public DateTime FechaLimite { get; set; }
    public EstadoReserva Estado { get; set; } = EstadoReserva.Activa;
    public string? Notas { get; set; }

    public int EspacioId { get; set; }
    public Espacio? Espacio { get; set; }
    public int VehiculoId { get; set; }
    public Vehiculo? Vehiculo { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public ApplicationUser? Usuario { get; set; }
}
