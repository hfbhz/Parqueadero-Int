namespace ParqueaderoInteligente.Domain.Entities;

public class TipoMembresia
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public decimal Precio { get; set; }
    public int DuracionDias { get; set; }
    /// <summary>Duración en meses calendario (1–12).</summary>
    public int DuracionMeses { get; set; }
    public bool LavadoGratisIncluido { get; set; } = true;
    public bool Activa { get; set; } = true;

    public ICollection<Membresia> Membresias { get; set; } = [];
}
