namespace Infrastructure.Services;

using Application.Interfaces;

/// On-disk storage under {webRoot}/uploads. Good enough for development and for
/// the demo; move to cloud storage later on.
public class LocalFileStorage : IFileStorage
{
    private const string PublicPrefix = "/uploads";

    private static readonly SemaphoreSlim Gate = new(2);

    private readonly string _uploadsRoot;

    public LocalFileStorage(string webRootPath)
    {
        _uploadsRoot = Path.Combine(webRootPath, "uploads");
        Directory.CreateDirectory(_uploadsRoot);
    }

    public async Task<StoredImage> SaveImageAsync(Stream content, string folder, CancellationToken ct = default)
    {
        var safeFolder = folder.Replace("..", string.Empty).Trim('/', '\\');
        var targetDir = Path.Combine(_uploadsRoot, safeFolder.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(targetDir);

        var name = $"{Guid.NewGuid():N}";
        var fileName = $"{name}{ImageVariants.OutputExtension}";
        var thumbFileName = $"{name}{ImageVariants.ThumbSuffix}{ImageVariants.OutputExtension}";
        var fullPath = Path.Combine(targetDir, fileName);
        var thumbPath = ImageVariants.ThumbnailPathFor(fullPath);

        await Gate.WaitAsync(ct);
        try
        {
            await ImageVariants.ProcessAsync(content, fullPath, thumbPath, ct);
        }
        finally
        {
            Gate.Release();
        }

        return new StoredImage(
            $"{PublicPrefix}/{safeFolder}/{fileName}",
            $"{PublicPrefix}/{safeFolder}/{thumbFileName}");
    }

    public string ThumbnailUrlFor(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return relativePath;

        var thumbTail = $"{ImageVariants.ThumbSuffix}{ImageVariants.OutputExtension}";
        if (relativePath.EndsWith(thumbTail, StringComparison.OrdinalIgnoreCase)) return relativePath;

        var lastSlash = relativePath.LastIndexOf('/');
        var dir = lastSlash < 0 ? string.Empty : relativePath[..(lastSlash + 1)];
        var fileName = relativePath[(lastSlash + 1)..];
        var lastDot = fileName.LastIndexOf('.');
        var stem = lastDot < 0 ? fileName : fileName[..lastDot];

        return $"{dir}{stem}{thumbTail}";
    }

    public void DeleteImage(string relativePath)
    {
        DeleteOne(relativePath);
        DeleteOne(ThumbnailUrlFor(relativePath));
    }

    private void DeleteOne(string relativePath)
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
            // The DB row is already gone; an orphan file must not break the operation.
        }
    }
}
