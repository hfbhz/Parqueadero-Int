using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Domain.Entities;

public class ElementoMapa
{
    public int Id { get; set; }
    public TipoElementoMapa Tipo { get; set; }
    public string Etiqueta { get; set; } = string.Empty;
    public int PosicionX { get; set; }
    public int PosicionY { get; set; }
    public int Ancho { get; set; } = 120;
    public int Alto { get; set; } = 48;
    public int Capa { get; set; } = 1;
}
