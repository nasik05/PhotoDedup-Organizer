using PhotoDedupOrganizer.Core.Models;

namespace PhotoDedupOrganizer.Core.Services;

public interface IImageHashService
{
    Task<ulong> ComputeDHashAsync(string path, CancellationToken cancellationToken = default);
    int HammingDistance(ulong left, ulong right);
}
