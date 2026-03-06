using PhotoDedupOrganizer.Core.Models;

namespace PhotoDedupOrganizer.UI.Models;

public sealed class DeleteOperation
{
    public required DateTime TimestampUtc { get; init; }
    public required string Reason { get; init; }
    public required IReadOnlyList<TrashMoveResult> Moves { get; init; }
}
