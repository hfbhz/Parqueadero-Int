namespace ParqueaderoInteligente.Domain.Entities;

public class Factura
{
    public int Id { get; set; }
    public string Numero { get; set; } = string.Empty;
    public DateTime FechaEmision { get; set; } = DateTime.UtcNow;
    public string? PdfUrl { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Total { get; set; }

    public int PagoId { get; set; }
    public Pago? Pago { get; set; }
    public int? ParqueoId { get; set; }
    public Parqueo? Parqueo { get; set; }
    public int? LavadoId { get; set; }
    public Lavado? Lavado { get; set; }
    public int? MembresiaId { get; set; }
    public Membresia? Membresia { get; set; }
}
