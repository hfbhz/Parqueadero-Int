namespace ParqueaderoInteligente.Web.Helpers;

public static class VehiculoFotoHelper
{
    private static readonly HashSet<string> ExtensionesPermitidas = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private const long MaxBytes = 5 * 1024 * 1024;

    public static async Task<(string? Url, string? Error)> GuardarFotoAsync(
        string webRootPath,
        IFormFile? archivo,
        CancellationToken cancellationToken = default)
    {
        if (archivo == null || archivo.Length == 0)
            return (null, null);

        if (archivo.Length > MaxBytes)
            return (null, "La foto de la licencia no puede superar 5 MB.");

        var extension = Path.GetExtension(archivo.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !ExtensionesPermitidas.Contains(extension))
            return (null, "Formato no permitido para la licencia. Use JPG, PNG o WEBP.");

        var uploads = Path.Combine(webRootPath, "uploads", "vehiculos");
        Directory.CreateDirectory(uploads);
        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var path = Path.Combine(uploads, fileName);

        await using (var stream = File.Create(path))
        {
            await archivo.CopyToAsync(stream, cancellationToken);
        }

        return ($"/uploads/vehiculos/{fileName}", null);
    }

    public static void EliminarFotoSiExiste(string webRootPath, string? fotoUrl)
    {
        if (string.IsNullOrWhiteSpace(fotoUrl) || !fotoUrl.StartsWith("/uploads/vehiculos/", StringComparison.OrdinalIgnoreCase))
            return;

        var relative = fotoUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var path = Path.Combine(webRootPath, relative);
        if (File.Exists(path))
            File.Delete(path);
    }
}
