namespace PhotoDedupOrganizer.Core.Models;

public sealed class TrashMoveResult
{
    public required string OriginalPath { get; init; }
    public required string TrashPath { get; init; }
}
