using PhotoDedupOrganizer.Core.Models;

namespace PhotoDedupOrganizer.Core.Services;

public sealed class SimilarPhotoService(IImageHashService imageHashService) : ISimilarPhotoService
{
    public async Task<IReadOnlyList<SimilarPhotoGroup>> FindSimilarAsync(
        IReadOnlyList<PhotoAsset> photos,
        int hammingThreshold,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(photos);

        if (photos.Count < 2)
        {
            return [];
        }

        foreach (var photo in photos)
        {
            cancellationToken.ThrowIfCancellationRequested();
            photo.DHash ??= await imageHashService.ComputeDHashAsync(photo.Path, cancellationToken);
        }

        var parent = new int[photos.Count];
        for (var i = 0; i < parent.Length; i++)
        {
            parent[i] = i;
        }

        for (var i = 0; i < photos.Count; i++)
        {
            for (var j = i + 1; j < photos.Count; j++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var distance = imageHashService.HammingDistance(photos[i].DHash!.Value, photos[j].DHash!.Value);
                if (distance <= hammingThreshold)
                {
                    Union(parent, i, j);
                }
            }
        }

        var grouped = photos.Select((photo, index) => new { photo, root = Find(parent, index) })
            .GroupBy(x => x.root)
            .Where(g => g.Count() > 1)
            .Select((g, index) => new SimilarPhotoGroup
            {
                GroupId = index + 1,
                Photos = g.Select(x => x.photo).OrderBy(p => p.Path).ToList()
            })
            .ToList();

        return grouped;
    }

    private static int Find(int[] parent, int node)
    {
        if (parent[node] == node)
        {
            return node;
        }

        parent[node] = Find(parent, parent[node]);
        return parent[node];
    }

    private static void Union(int[] parent, int left, int right)
    {
        var rootLeft = Find(parent, left);
        var rootRight = Find(parent, right);

        if (rootLeft != rootRight)
        {
            parent[rootRight] = rootLeft;
        }
    }
}
