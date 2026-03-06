namespace PhotoDedupOrganizer.Data.Repositories;

public sealed class TaggedPhoto
{
    public required long PhotoId { get; init; }
    public required string Path { get; init; }
    public required DateTime CaptureDate { get; init; }
    public required IReadOnlyList<string> Tags { get; init; }
}
