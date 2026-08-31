namespace Infrastructure.Services;

using Application.Interfaces;

/// Almacenamiento en disco bajo {webRoot}/uploads. Suficiente para desarrollo y
/// para la demo; migrar a almacenamiento cloud para el futuro.
public class LocalFileStorage : IFileStorage
{
    private const string PublicPrefix = "/uploads";
    private readonly string _uploadsRoot;

    public LocalFileStorage(string webRootPath)
    {
        _uploadsRoot = Path.Combine(webRootPath, "uploads");
        Directory.CreateDirectory(_uploadsRoot);
    }

    public async Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken ct = default)
    {
        var safeFolder = folder.Replace("..", string.Empty).Trim('/', '\\');
        var targetDir = Path.Combine(_uploadsRoot, safeFolder.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(targetDir);

        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var fullPath = Path.Combine(targetDir, fileName);

        await using var file = File.Create(fullPath);
        await content.CopyToAsync(file, ct);

        return $"{PublicPrefix}/{safeFolder}/{fileName}";
    }

    public void Delete(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return;
        if (!relativePath.StartsWith(PublicPrefix, StringComparison.OrdinalIgnoreCase)) return;

        var withoutPrefix = relativePath[PublicPrefix.Length..].TrimStart('/');
        if (withoutPrefix.Contains("..")) return;

        var fullPath = Path.Combine(_uploadsRoot, withoutPrefix.Replace('/', Path.DirectorySeparatorChar));

        try
        {
            if (File.Exists(fullPath)) File.Delete(fullPath);
        }
        catch (IOException)
        {
            // El registro en BD ya se borró; un archivo huérfano no debe romper la operación.
        }
    }
}
