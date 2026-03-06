using PhotoDedupOrganizer.Core.Models;

namespace PhotoDedupOrganizer.Core.Services;

public interface IPhotoScannerService
{
    Task<IReadOnlyList<PhotoAsset>> ScanAsync(IEnumerable<string> folders, CancellationToken cancellationToken = default);
}
