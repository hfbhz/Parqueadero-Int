using System.ComponentModel.DataAnnotations;
using ParqueaderoInteligente.Application.LPR.DTOs;
using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Application.LPR.ViewModels;

public class LprCameraFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    [Display(Name = "Nombre")]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Tipo de cámara")]
    public TipoCamaraLpr Tipo { get; set; } = TipoCamaraLpr.WebcamUsb;

    [StringLength(500)]
    [Display(Name = "URL / stream")]
    public string? Url { get; set; }

    [StringLength(500)]
    [Display(Name = "RTSP")]
    public string? RtspUrl { get; set; }

    [Required, StringLength(120)]
    [Display(Name = "Ubicación")]
    public string Ubicacion { get; set; } = string.Empty;

    [Display(Name = "Activa")]
    public bool Activa { get; set; } = true;

    [Display(Name = "Cámara predeterminada")]
    public bool EsPredeterminada { get; set; }

    [Display(Name = "Modo de operación")]
    public ModoOperacionLpr ModoOperacion { get; set; } = ModoOperacionLpr.Automatico;
}

public class LprScanViewModel
{
    public int CameraId { get; set; }
    public TipoCaptura TipoOperacion { get; set; } = TipoCaptura.Entrada;
    public string? PlacaManual { get; set; }
    public IReadOnlyList<LprCameraDto> Camaras { get; set; } = Array.Empty<LprCameraDto>();
}
