namespace ParqueaderoInteligente.Domain.Entities.Lpr;

public class PlateImage
{
    public int Id { get; set; }
    public int PlateDetectionId { get; set; }
    public string RutaImagen { get; set; } = string.Empty;
    public string? RutaRecorte { get; set; }
    public bool EsOriginal { get; set; } = true;
    public DateTime Fecha { get; set; } = DateTime.UtcNow;

    public PlateDetection Deteccion { get; set; } = null!;
}
