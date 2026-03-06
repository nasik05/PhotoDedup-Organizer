namespace PhotoDedupOrganizer.Core.Models;

public sealed class PhotoAsset
{
    public required string Path { get; init; }
    public required string RootFolder { get; init; }
    public required long FileSize { get; init; }
    public required DateTime CaptureDate { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
    public string? Sha256 { get; set; }
    public ulong? DHash { get; set; }
}
