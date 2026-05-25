using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Domain.Entities;

public class Espacio
{
    public int Id { get; set; }
    public string Numero { get; set; } = string.Empty;
    public int PosicionX { get; set; }
    public int PosicionY { get; set; }
    public int Ancho { get; set; } = 100;
    public int Alto { get; set; } = 60;
    /// <summary>Grados 0–359, sentido horario.</summary>
    public int Rotacion { get; set; }
    public EstadoEspacio Estado { get; set; } = EstadoEspacio.Libre;
    public bool Activo { get; set; } = true;

    public ICollection<Parqueo> Parqueos { get; set; } = [];
    public ICollection<Reserva> Reservas { get; set; } = [];
}
