using System.Globalization;
using PhotoDedupOrganizer.Core.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;

namespace PhotoDedupOrganizer.Core.Services;

public sealed class PhotoScannerService : IPhotoScannerService
{
    private static readonly HashSet<string> SupportedExtensions =
    [
        ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff", ".webp", ".heic"
    ];

    public async Task<IReadOnlyList<PhotoAsset>> ScanAsync(IEnumerable<string> folders, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(folders);

        var result = new List<PhotoAsset>();

        foreach (var folder in folders.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*.*", SearchOption.AllDirectories))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var extension = Path.GetExtension(file);
                if (!SupportedExtensions.Contains(extension))
                {
                    continue;
                }

                try
                {
                    var info = new FileInfo(file);
                    var (captureDate, width, height) = await ReadMetadataAsync(file, info, cancellationToken);

                    result.Add(new PhotoAsset
                    {
                        Path = file,
                        RootFolder = folder,
                        FileSize = info.Length,
                        CaptureDate = captureDate,
                        Width = width,
                        Height = height
                    });
                }
                catch
                {
                    // Skip unreadable files to keep scan resilient.
                }
            }
        }

        return result;
    }

    private static async Task<(DateTime captureDate, int width, int height)> ReadMetadataAsync(
        string file,
        FileInfo info,
        CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(file);
        var imageInfo = await Image.IdentifyAsync(stream, cancellationToken);

        if (imageInfo is null)
        {
            return (info.LastWriteTime, 0, 0);
        }

        var date = TryGetExifDate(imageInfo.Metadata.ExifProfile) ?? info.LastWriteTime;
        return (date, imageInfo.Width, imageInfo.Height);
    }

    private static DateTime? TryGetExifDate(ExifProfile? profile)
    {
        if (profile is null)
        {
            return null;
        }

        var dateEntry = profile.Values.FirstOrDefault(v => v.Tag == ExifTag.DateTimeOriginal);
        var value = dateEntry?.GetValue()?.ToString();
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (DateTime.TryParseExact(
                value,
                "yyyy:MM:dd HH:mm:ss",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeLocal,
                out var parsed))
        {
            return parsed;
        }

        return null;
    }
}
