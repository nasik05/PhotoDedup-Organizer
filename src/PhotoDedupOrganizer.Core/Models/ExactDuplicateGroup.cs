namespace PhotoDedupOrganizer.Core.Models;

public sealed class ExactDuplicateGroup
{
    public required string Signature { get; init; }
    public required IReadOnlyList<PhotoAsset> Photos { get; init; }
}
