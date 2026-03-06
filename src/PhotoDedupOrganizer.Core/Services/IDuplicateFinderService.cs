using PhotoDedupOrganizer.Core.Models;

namespace PhotoDedupOrganizer.Core.Services;

public interface IDuplicateFinderService
{
    Task<IReadOnlyList<ExactDuplicateGroup>> FindExactDuplicatesAsync(IReadOnlyList<PhotoAsset> photos, CancellationToken cancellationToken = default);
}
