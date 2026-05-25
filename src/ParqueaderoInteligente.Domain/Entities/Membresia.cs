namespace ParqueaderoInteligente.Domain.Entities;

public class Membresia
{
    public int Id { get; set; }
    public DateTime Inicio { get; set; }
    public DateTime Fin { get; set; }
    public string QrCode { get; set; } = string.Empty;
    public bool Activa { get; set; } = true;
    public bool RenovacionAutomatica { get; set; }

    public int TipoMembresiaId { get; set; }
    public TipoMembresia? TipoMembresia { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public ApplicationUser? Usuario { get; set; }

    public Factura? Factura { get; set; }
}
