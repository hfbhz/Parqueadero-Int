using Microsoft.EntityFrameworkCore;
using ParqueaderoInteligente.Infrastructure.Data;

namespace ParqueaderoInteligente.Infrastructure.Mapping;

public static class ParqueoImagenHelper
{
    public static async Task<(string? Url, string? Recorte)> ObtenerImagenPlacaAsync(
        AppDbContext context, int parqueoId, CancellationToken ct = default)
    {
        var mapa = await ObtenerImagenesPorParqueoIdsAsync(context, new[] { parqueoId }, ct);
        return mapa.TryGetValue(parqueoId, out var img) ? img : (null, null);
    }

    public static async Task<Dictionary<int, (string? Url, string? Recorte)>> ObtenerImagenesPorParqueoIdsAsync(
        AppDbContext context, IEnumerable<int> parqueoIds, CancellationToken ct = default)
    {
        var ids = parqueoIds.Distinct().ToList();
        var result = ids.ToDictionary(id => id, _ => (Url: (string?)null, Recorte: (string?)null));
        if (ids.Count == 0) return result;

        var capturas = await context.CapturasPlaca.AsNoTracking()
            .Where(c => c.ParqueoId != null && ids.Contains(c.ParqueoId.Value))
            .OrderByDescending(c => c.Fecha)
            .ToListAsync(ct);
        foreach (var g in capturas.GroupBy(c => c.ParqueoId!.Value))
        {
            var c = g.First();
            result[g.Key] = (c.ImagenUrl, c.ImagenUrl);
        }

        var faltan = ids.Where(id => result[id].Url == null).ToList();
        if (faltan.Count == 0) return result;

        var detecciones = await context.PlateDetections.AsNoTracking()
            .Include(d => d.Imagenes)
            .Where(d => d.ParqueoId != null && faltan.Contains(d.ParqueoId.Value))
            .OrderByDescending(d => d.Fecha)
            .ToListAsync(ct);
        foreach (var g in detecciones.GroupBy(d => d.ParqueoId!.Value))
        {
            var d = g.First();
            var original = d.Imagenes.FirstOrDefault(i => i.EsOriginal)?.RutaImagen
                ?? d.Imagenes.FirstOrDefault()?.RutaImagen;
            var recorte = d.Imagenes.FirstOrDefault(i => !i.EsOriginal)?.RutaRecorte
                ?? d.Imagenes.FirstOrDefault(i => !i.EsOriginal)?.RutaImagen;
            result[g.Key] = (original, recorte ?? original);
        }

        return result;
    }
}
