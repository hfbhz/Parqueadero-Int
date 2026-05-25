using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Domain.Entities;

public class ServicioLavado
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public decimal Precio { get; set; }
    public int DuracionEstimadaMinutos { get; set; }
    public bool Activo { get; set; } = true;

    public ICollection<Lavado> Lavados { get; set; } = [];
}

public class Lavado
{
    public int Id { get; set; }
    public EstadoLavado Estado { get; set; } = EstadoLavado.Pendiente;
    public int ColaPosicion { get; set; }
    public string? FotoAntes { get; set; }
    public string? FotoDespues { get; set; }
    public decimal Precio { get; set; }
    public DateTime? Inicio { get; set; }
    public DateTime? Fin { get; set; }
    public DateTime FechaSolicitud { get; set; } = DateTime.UtcNow;

    public int VehiculoId { get; set; }
    public Vehiculo? Vehiculo { get; set; }
    public int ServicioLavadoId { get; set; }
    public ServicioLavado? ServicioLavado { get; set; }
    public string? EmpleadoId { get; set; }
    public ApplicationUser? Empleado { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public ApplicationUser? Usuario { get; set; }

    public Factura? Factura { get; set; }
}
