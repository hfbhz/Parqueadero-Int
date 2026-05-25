namespace ParqueaderoInteligente.Domain.Entities;

public class Parqueo
{
    public int Id { get; set; }
    public DateTime Entrada { get; set; }
    public DateTime? Salida { get; set; }
    public int? TiempoTotalMinutos { get; set; }
    public decimal ValorTotal { get; set; }
    public bool Activo { get; set; } = true;

    public int EspacioId { get; set; }
    public Espacio? Espacio { get; set; }
    public int VehiculoId { get; set; }
    public Vehiculo? Vehiculo { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public ApplicationUser? Usuario { get; set; }

    public Factura? Factura { get; set; }
}
