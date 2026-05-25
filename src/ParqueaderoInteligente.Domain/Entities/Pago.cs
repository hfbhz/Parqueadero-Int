using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Domain.Entities;

public class Pago
{
    public int Id { get; set; }
    public decimal Monto { get; set; }
    public MetodoPago Metodo { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
    public string? Referencia { get; set; }
    public string? Descripcion { get; set; }
    /// <summary>Si es false, el pago (p. ej. efectivo en taquilla) espera confirmación del administrador.</summary>
    public bool Confirmado { get; set; } = true;
    public int? MembresiaRenovacionId { get; set; }
    public int? MembresiaRenovacionMeses { get; set; }

    public string UsuarioId { get; set; } = string.Empty;
    public ApplicationUser? Usuario { get; set; }

    public Factura? Factura { get; set; }
}
