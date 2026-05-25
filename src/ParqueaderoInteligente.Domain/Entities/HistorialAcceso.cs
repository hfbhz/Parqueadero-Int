namespace ParqueaderoInteligente.Domain.Entities;

public class HistorialAcceso
{
    public int Id { get; set; }
    public string? UsuarioId { get; set; }
    public ApplicationUser? Usuario { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
    public string? Ip { get; set; }
    public string? UserAgent { get; set; }
    public bool Exito { get; set; }
    public string? Detalle { get; set; }
}
