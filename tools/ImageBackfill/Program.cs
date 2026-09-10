using Infrastructure.Services;
using SixLabors.ImageSharp;

var root = ArgValue("--root") ?? Path.Combine("src", "Api", "wwwroot", "uploads");
var backup = ArgValue("--backup") ?? $"uploads-backup-{DateTime.Now:yyyyMMddHHmm}";
var dryRun = args.Contains("--dry-run");

root = Path.GetFullPath(root);
backup = Path.GetFullPath(backup);

if (!Directory.Exists(root))
{
    Console.Error.WriteLine($"No existe la carpeta de imágenes: {root}");
    return 1;
}

if (backup.StartsWith(root, StringComparison.OrdinalIgnoreCase))
{
    Console.Error.WriteLine("El backup no puede estar dentro de la carpeta servida.");
    return 1;
}

var extensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };

var files = Directory
    .EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
    .Where(p => extensions.Contains(Path.GetExtension(p).ToLowerInvariant()))
    .Where(p => !Path.GetFileNameWithoutExtension(p)
        .EndsWith(ImageVariants.ThumbSuffix, StringComparison.OrdinalIgnoreCase))
    .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
    .ToList();

Console.WriteLine($"Carpeta   : {root}");
Console.WriteLine($"Backup    : {(dryRun ? "(dry-run, no se escribe)" : backup)}");
Console.WriteLine($"Archivos  : {files.Count}");
Console.WriteLine();
Console.WriteLine($"{"Archivo",-52} {"Antes",12} {"Después",12} {"Thumb",10}  Acción");
Console.WriteLine(new string('-', 108));

long totalBefore = 0, totalAfter = 0, totalThumb = 0;
int resized = 0, thumbed = 0, skipped = 0, failed = 0;

foreach (var path in files)
{
    var relative = Path.GetRelativePath(root, path);
    var isJpeg = Path.GetExtension(path).ToLowerInvariant() is ".jpg" or ".jpeg";
    var thumbPath = ImageVariants.ThumbnailPathFor(path);
    var sizeBefore = new FileInfo(path).Length;
    totalBefore += sizeBefore;

    try
    {
        var info = await Image.IdentifyAsync(path);
        var needsResize = isJpeg && (info.Width > ImageVariants.FullMaxSide || info.Height > ImageVariants.FullMaxSide);
        var needsThumb = !File.Exists(thumbPath);

        if (!needsResize && !needsThumb)
        {
            skipped++;
            totalAfter += sizeBefore;
            totalThumb += new FileInfo(thumbPath).Length;
            Console.WriteLine($"{Trim(relative),-52} {sizeBefore,12:N0} {"-",12} {"-",10}  skip");
            continue;
        }

        var action = needsResize ? (needsThumb ? "resize+thumb" : "resize") : "thumb";

        if (dryRun)
        {
            if (needsResize) resized++;
            if (needsThumb) thumbed++;
            totalAfter += sizeBefore;
            Console.WriteLine(
                $"{Trim(relative),-52} {sizeBefore,12:N0} {"?",12} {"?",10}  {action} ({info.Width}x{info.Height})");
            continue;
        }

        if (needsResize)
        {
            var backupPath = Path.Combine(backup, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(backupPath)!);
            File.Copy(path, backupPath, overwrite: true);

            var tmpPath = path + ".tmp";
            await using (var source = File.OpenRead(path))
            {
                await ImageVariants.ProcessAsync(source, tmpPath, thumbPath);
            }

            File.Move(tmpPath, path, overwrite: true);
            resized++;
            if (needsThumb) thumbed++;
        }
        else
        {
            await using var source = File.OpenRead(path);
            await ImageVariants.WriteThumbnailAsync(source, thumbPath);
            thumbed++;
        }

        var sizeAfter = new FileInfo(path).Length;
        var sizeThumb = new FileInfo(thumbPath).Length;
        totalAfter += sizeAfter;
        totalThumb += sizeThumb;

        Console.WriteLine($"{Trim(relative),-52} {sizeBefore,12:N0} {sizeAfter,12:N0} {sizeThumb,10:N0}  {action}");
    }
    catch (Exception ex)
    {
        failed++;
        totalAfter += sizeBefore;
        Console.WriteLine($"{Trim(relative),-52} {sizeBefore,12:N0} {"-",12} {"-",10}  ERROR: {ex.Message}");
    }
}

Console.WriteLine(new string('-', 108));
Console.WriteLine($"{"TOTAL",-52} {totalBefore,12:N0} {totalAfter,12:N0} {totalThumb,10:N0}");
Console.WriteLine();
Console.WriteLine($"Redimensionados: {resized}   Thumbs: {thumbed}   Sin cambios: {skipped}   Fallidos: {failed}");

if (dryRun)
    Console.WriteLine("\nDry-run: no se modificó ningún archivo. Corré sin --dry-run para aplicar.");

return failed > 0 ? 1 : 0;

string? ArgValue(string name)
{
    var i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}

static string Trim(string value) =>
    value.Length <= 52 ? value : "..." + value[^49..];
