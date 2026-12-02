namespace Infrastructure.Services;

using Application.Exceptions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

public static class ImageVariants
{
    public const int FullMaxSide = 1600;
    public const int ThumbSide = 160;
    public const long MaxPixels = 50_000_000;
    public const string ThumbSuffix = "_thumb";
    public const string OutputExtension = ".jpg";

    private const int FullQuality = 82;
    private const int ThumbQuality = 75;

    private static readonly Configuration AcceptedFormats = new(
        new JpegConfigurationModule(),
        new PngConfigurationModule(),
        new WebpConfigurationModule());

    public static string ThumbnailPathFor(string fullPath)
    {
        var dir = Path.GetDirectoryName(fullPath);
        var name = Path.GetFileNameWithoutExtension(fullPath);
        var thumbName = $"{name}{ThumbSuffix}{OutputExtension}";

        return string.IsNullOrEmpty(dir) ? thumbName : Path.Combine(dir, thumbName);
    }

    public static async Task ProcessAsync(
        Stream source,
        string fullDestPath,
        string thumbDestPath,
        CancellationToken ct = default)
    {
        ImageInfo info;
        try
        {
            info = await Image.IdentifyAsync(new DecoderOptions { Configuration = AcceptedFormats }, source, ct);
        }
        catch (UnknownImageFormatException)
        {
            throw new InvalidImageException("El archivo no es una imagen válida.");
        }
        catch (InvalidImageContentException)
        {
            throw new InvalidImageException("El archivo no es una imagen válida.");
        }

        if ((long)info.Width * info.Height > MaxPixels)
            throw new InvalidImageException("La imagen supera las dimensiones máximas.");

        source.Position = 0;

        var oversized = info.Width > FullMaxSide || info.Height > FullMaxSide;

        var decoderOptions = new DecoderOptions
        {
            Configuration = AcceptedFormats,
            MaxFrames = 1,
            TargetSize = oversized ? new Size(FullMaxSide, FullMaxSide) : null
        };

        using var image = await Image.LoadAsync(decoderOptions, source, ct);

        image.Mutate(x =>
        {
            x.AutoOrient();
            x.BackgroundColor(Color.White);

            if (image.Width > FullMaxSide || image.Height > FullMaxSide)
            {
                x.Resize(new ResizeOptions
                {
                    Mode = ResizeMode.Max,
                    Size = new Size(FullMaxSide, FullMaxSide)
                });
            }
        });

        image.Metadata.ExifProfile = null;
        image.Metadata.XmpProfile = null;
        image.Metadata.IptcProfile = null;

        try
        {
            await image.SaveAsJpegAsync(fullDestPath, new JpegEncoder { Quality = FullQuality }, ct);

            using var thumb = image.Clone(x => x.Resize(new ResizeOptions
            {
                Mode = ResizeMode.Crop,
                Size = new Size(ThumbSide, ThumbSide),
                Position = AnchorPositionMode.Center
            }));

            await thumb.SaveAsJpegAsync(thumbDestPath, new JpegEncoder { Quality = ThumbQuality }, ct);
        }
        catch
        {
            TryDelete(fullDestPath);
            TryDelete(thumbDestPath);
            throw;
        }
    }

    public static async Task WriteThumbnailAsync(
        Stream source,
        string thumbDestPath,
        CancellationToken ct = default)
    {
        using var image = await Image.LoadAsync(new DecoderOptions { Configuration = AcceptedFormats }, source, ct);

        image.Mutate(x =>
        {
            x.AutoOrient();
            x.BackgroundColor(Color.White);
            x.Resize(new ResizeOptions
            {
                Mode = ResizeMode.Crop,
                Size = new Size(ThumbSide, ThumbSide),
                Position = AnchorPositionMode.Center
            });
        });

        image.Metadata.ExifProfile = null;
        image.Metadata.XmpProfile = null;
        image.Metadata.IptcProfile = null;

        try
        {
            await image.SaveAsJpegAsync(thumbDestPath, new JpegEncoder { Quality = ThumbQuality }, ct);
        }
        catch
        {
            TryDelete(thumbDestPath);
            throw;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (IOException)
        {
        }
    }
}
