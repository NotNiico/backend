namespace Application.Interfaces;

public record StoredImage(string Url, string ThumbnailUrl);

public interface IFileStorage
{
    Task<StoredImage> SaveImageAsync(Stream content, string folder, CancellationToken ct = default);

    void DeleteImage(string relativePath);

    string ThumbnailUrlFor(string relativePath);
}
