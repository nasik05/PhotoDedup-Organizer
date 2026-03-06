using PhotoDedupOrganizer.Core.Models;

namespace PhotoDedupOrganizer.Core.Services;

public interface ISimilarPhotoService
{
    Task<IReadOnlyList<SimilarPhotoGroup>> FindSimilarAsync(
        IReadOnlyList<PhotoAsset> photos,
        int hammingThreshold,
        CancellationToken cancellationToken = default);
}
