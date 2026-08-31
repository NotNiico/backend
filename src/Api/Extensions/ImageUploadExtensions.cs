namespace Api.Extensions;

/// Helpers compartidos por los endpoints que suben imágenes.
public static class ImageUploadExtensions
{
    public const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private static readonly string[] AllowedContentTypes =
        { "image/jpeg", "image/png", "image/webp" };

    /// Valida tipo y tamaño. Devuelve la extensión normalizada, o un mensaje de error.
    public static (string? Extension, string? Error) ValidateImage(this IFormFile? file)
    {
        if (file == null || file.Length == 0)
            return (null, "Archivo de imagen requerido.");

        if (file.Length > MaxFileSizeBytes)
            return (null, "La imagen supera el máximo de 5 MB.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return (null, "Formato no permitido. Usá JPG, PNG o WEBP.");

        if (!AllowedContentTypes.Contains(file.ContentType?.ToLowerInvariant()))
            return (null, "El contenido del archivo no es una imagen válida.");

        return (extension, null);
    }

    /// Convierte una ruta relativa guardada en BD (/uploads/...) en URL absoluta.
    /// Se arma con el host y el scheme del request en vez de persistirla porque la
    /// misma API se consume desde varios hosts a la vez (el panel web por localhost,
    /// la app mobile por la IP de la red) y, en producción, por un dominio con HTTPS.
    /// Una URL absoluta guardada serviría para uno solo de esos clientes.
    public static string? ToAbsoluteUrl(this HttpRequest request, string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return null;
        if (relativePath.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return relativePath;

        return $"{request.Scheme}://{request.Host}{relativePath}";
    }
}
