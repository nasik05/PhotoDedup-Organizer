using PhotoDedupOrganizer.Core.Models;

namespace PhotoDedupOrganizer.Core.Services;

public interface IPhotoOrganizerService
{
    Task OrganizeByDateAsync(
        IReadOnlyList<PhotoAsset> photos,
        string destinationRoot,
        bool copyFiles,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TrashMoveResult>> MoveToTrashAsync(IReadOnlyList<PhotoAsset> photos, CancellationToken cancellationToken = default);

    Task RestoreFromTrashAsync(IReadOnlyList<TrashMoveResult> moves, CancellationToken cancellationToken = default);
}
