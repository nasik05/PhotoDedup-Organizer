using PhotoDedupOrganizer.Core.Models;

namespace PhotoDedupOrganizer.Core.Services;

public sealed class DuplicateFinderService : IDuplicateFinderService
{
    public async Task<IReadOnlyList<ExactDuplicateGroup>> FindExactDuplicatesAsync(
        IReadOnlyList<PhotoAsset> photos,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(photos);

        var groups = photos.GroupBy(p => p.FileSize)
            .Where(g => g.Count() > 1)
            .ToList();

        var result = new List<ExactDuplicateGroup>();

        foreach (var group in groups)
        {
            cancellationToken.ThrowIfCancellationRequested();

            foreach (var photo in group)
            {
                photo.Sha256 ??= await FileHashService.ComputeSha256Async(photo.Path, cancellationToken);
            }

            var exactGroups = group
                .Where(p => !string.IsNullOrWhiteSpace(p.Sha256))
                .GroupBy(p => p.Sha256!, StringComparer.Ordinal)
                .Where(g => g.Count() > 1)
                .OrderByDescending(g => g.Count());

            foreach (var exact in exactGroups)
            {
                result.Add(new ExactDuplicateGroup
                {
                    Signature = exact.Key,
                    Photos = exact.OrderBy(p => p.Path).ToList()
                });
            }
        }

        return result.OrderByDescending(g => g.Photos.Count).ToList();
    }
}
