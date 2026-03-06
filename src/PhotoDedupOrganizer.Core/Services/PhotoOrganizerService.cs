using PhotoDedupOrganizer.Core.Models;

namespace PhotoDedupOrganizer.Core.Services;

public sealed class PhotoOrganizerService : IPhotoOrganizerService
{
    public async Task OrganizeByDateAsync(
        IReadOnlyList<PhotoAsset> photos,
        string destinationRoot,
        bool copyFiles,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(photos);

        Directory.CreateDirectory(destinationRoot);

        foreach (var photo in photos)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var datePath = Path.Combine(
                destinationRoot,
                photo.CaptureDate.ToString("yyyy"),
                photo.CaptureDate.ToString("MM"),
                photo.CaptureDate.ToString("dd"));

            Directory.CreateDirectory(datePath);
            var targetPath = BuildUniquePath(datePath, Path.GetFileName(photo.Path));

            if (copyFiles)
            {
                File.Copy(photo.Path, targetPath, overwrite: false);
            }
            else
            {
                File.Move(photo.Path, targetPath);
            }

            await Task.Yield();
        }
    }

    public async Task<IReadOnlyList<TrashMoveResult>> MoveToTrashAsync(IReadOnlyList<PhotoAsset> photos, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(photos);

        var moved = new List<TrashMoveResult>(photos.Count);

        foreach (var photo in photos)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!File.Exists(photo.Path))
            {
                continue;
            }

            var relative = Path.GetRelativePath(photo.RootFolder, photo.Path);
            var targetDirectory = Path.Combine(photo.RootFolder, "_Trash", Path.GetDirectoryName(relative) ?? string.Empty);
            Directory.CreateDirectory(targetDirectory);

            var targetPath = BuildUniquePath(targetDirectory, Path.GetFileName(photo.Path));
            File.Move(photo.Path, targetPath);

            moved.Add(new TrashMoveResult
            {
                OriginalPath = photo.Path,
                TrashPath = targetPath
            });

            await Task.Yield();
        }

        return moved;
    }

    public async Task RestoreFromTrashAsync(IReadOnlyList<TrashMoveResult> moves, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(moves);

        foreach (var move in moves)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!File.Exists(move.TrashPath))
            {
                continue;
            }

            var originalDir = Path.GetDirectoryName(move.OriginalPath);
            if (!string.IsNullOrWhiteSpace(originalDir))
            {
                Directory.CreateDirectory(originalDir);
            }

            var restorePath = BuildUniquePath(originalDir ?? string.Empty, Path.GetFileName(move.OriginalPath));
            File.Move(move.TrashPath, restorePath);

            await Task.Yield();
        }
    }

    private static string BuildUniquePath(string directory, string fileName)
    {
        var destination = Path.Combine(directory, fileName);
        if (!File.Exists(destination))
        {
            return destination;
        }

        var name = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);
        var index = 1;

        while (true)
        {
            var candidate = Path.Combine(directory, $"{name}_{index}{extension}");
            if (!File.Exists(candidate))
            {
                return candidate;
            }

            index++;
        }
    }
}
