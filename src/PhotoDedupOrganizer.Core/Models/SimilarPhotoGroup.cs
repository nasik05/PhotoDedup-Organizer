namespace PhotoDedupOrganizer.Core.Models;

public sealed class SimilarPhotoGroup
{
    public required int GroupId { get; init; }
    public required IReadOnlyList<PhotoAsset> Photos { get; init; }
}
