using ParqueaderoInteligente.Application.LPR.DTOs;
using ParqueaderoInteligente.Domain.Entities.Lpr;

namespace ParqueaderoInteligente.Infrastructure.Mapping;

public static class LprMapper
{
    public static LprCameraDto ToCameraDto(LprCamera c) =>
        new(c.Id, c.Nombre, c.Tipo, c.Url, c.RtspUrl, c.Ubicacion, c.Activa, c.EsPredeterminada,
            c.Estado, c.ModoOperacion, c.FechaCreacion, c.UltimaConexion);

    public static PlateImageDto ToImageDto(PlateImage i) =>
        new(i.Id, i.RutaImagen, i.RutaRecorte, i.EsOriginal, i.Fecha);

    public static PlateDetectionDto ToDetectionDto(PlateDetection d, int? espacioIdActivo = null) =>
        new(d.Id, d.PlacaDetectada, d.Confianza, d.TipoOperacion, d.CameraId,
            d.Camera?.Nombre ?? "", d.Camera?.Ubicacion ?? "",
            d.Usuario?.Nombre, d.Vehiculo != null ? $"{d.Vehiculo.Marca} {d.Vehiculo.Modelo}" : null,
            d.ParqueoId, d.Exitoso, d.Mensaje, d.TiempoProcesoMs, d.Fecha,
            d.Imagenes.OrderByDescending(i => i.EsOriginal).Select(ToImageDto).ToList(),
            espacioIdActivo);

    public static LprLogDto ToLogDto(LprLog l) =>
        new(l.Id, l.PlateDetectionId, l.CameraId, l.Nivel, l.Mensaje, l.Detalle, l.Fecha);
}
