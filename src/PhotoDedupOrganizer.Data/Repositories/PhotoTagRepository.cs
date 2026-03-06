using Microsoft.Data.Sqlite;
using PhotoDedupOrganizer.Core.Models;

namespace PhotoDedupOrganizer.Data.Repositories;

public sealed class PhotoTagRepository(DatabaseContext databaseContext)
{
    public async Task UpsertPhotosAsync(IEnumerable<PhotoAsset> photos, CancellationToken cancellationToken = default)
    {
        var photoList = photos.ToList();
        if (photoList.Count == 0)
        {
            return;
        }

        await using var connection = new SqliteConnection(databaseContext.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        using var tx = connection.BeginTransaction();

        var command = connection.CreateCommand();
        command.Transaction = tx;
        command.CommandText = @"
INSERT INTO Photos(Path, CaptureDate, Width, Height, FileSize, Sha256, DHash)
VALUES ($path, $captureDate, $width, $height, $fileSize, $sha256, $dhash)
ON CONFLICT(Path) DO UPDATE SET
    CaptureDate = excluded.CaptureDate,
    Width = excluded.Width,
    Height = excluded.Height,
    FileSize = excluded.FileSize,
    Sha256 = COALESCE(excluded.Sha256, Photos.Sha256),
    DHash = COALESCE(excluded.DHash, Photos.DHash);";

        var pPath = command.Parameters.Add("$path", SqliteType.Text);
        var pCapture = command.Parameters.Add("$captureDate", SqliteType.Text);
        var pWidth = command.Parameters.Add("$width", SqliteType.Integer);
        var pHeight = command.Parameters.Add("$height", SqliteType.Integer);
        var pSize = command.Parameters.Add("$fileSize", SqliteType.Integer);
        var pSha = command.Parameters.Add("$sha256", SqliteType.Text);
        var pDHash = command.Parameters.Add("$dhash", SqliteType.Integer);

        foreach (var photo in photoList)
        {
            pPath.Value = photo.Path;
            pCapture.Value = photo.CaptureDate.ToString("O");
            pWidth.Value = photo.Width;
            pHeight.Value = photo.Height;
            pSize.Value = photo.FileSize;
            pSha.Value = (object?)photo.Sha256 ?? DBNull.Value;
            pDHash.Value = photo.DHash.HasValue ? (long)photo.DHash.Value : DBNull.Value;

            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await tx.CommitAsync(cancellationToken);
    }

    public async Task EnrichHashesAsync(IReadOnlyList<PhotoAsset> photos, CancellationToken cancellationToken = default)
    {
        if (photos.Count == 0)
        {
            return;
        }

        await using var connection = new SqliteConnection(databaseContext.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        var map = photos.ToDictionary(p => p.Path, StringComparer.OrdinalIgnoreCase);

        const int chunkSize = 500;
        for (var i = 0; i < photos.Count; i += chunkSize)
        {
            var chunk = photos.Skip(i).Take(chunkSize).ToList();
            var names = new List<string>(chunk.Count);
            var command = connection.CreateCommand();

            for (var j = 0; j < chunk.Count; j++)
            {
                var param = $"$p{j}";
                names.Add(param);
                command.Parameters.AddWithValue(param, chunk[j].Path);
            }

            command.CommandText = $@"
SELECT Path, Sha256, DHash
FROM Photos
WHERE Path IN ({string.Join(",", names)});";

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var path = reader.GetString(0);
                if (!map.TryGetValue(path, out var photo))
                {
                    continue;
                }

                if (!reader.IsDBNull(1))
                {
                    photo.Sha256 = reader.GetString(1);
                }

                if (!reader.IsDBNull(2))
                {
                    photo.DHash = unchecked((ulong)reader.GetInt64(2));
                }
            }
        }
    }

    public async Task AddTagToPhotoAsync(string photoPath, string tagName, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(databaseContext.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        var photoId = await GetPhotoIdByPathAsync(connection, photoPath, cancellationToken);
        if (photoId is null)
        {
            return;
        }

        var tagId = await EnsureTagAsync(connection, tagName, cancellationToken);

        var linkCommand = connection.CreateCommand();
        linkCommand.CommandText = @"
INSERT OR IGNORE INTO PhotoTags(PhotoId, TagId)
VALUES ($photoId, $tagId);";

        linkCommand.Parameters.AddWithValue("$photoId", photoId.Value);
        linkCommand.Parameters.AddWithValue("$tagId", tagId);
        await linkCommand.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task RemoveTagFromPhotoAsync(string photoPath, string tagName, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(databaseContext.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = @"
DELETE FROM PhotoTags
WHERE PhotoId = (SELECT Id FROM Photos WHERE Path = $path)
  AND TagId = (SELECT Id FROM Tags WHERE Name = $tagName);";

        command.Parameters.AddWithValue("$path", photoPath);
        command.Parameters.AddWithValue("$tagName", tagName);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetTagsForPhotoAsync(string photoPath, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(databaseContext.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = @"
SELECT t.Name
FROM Tags t
JOIN PhotoTags pt ON pt.TagId = t.Id
JOIN Photos p ON p.Id = pt.PhotoId
WHERE p.Path = $path
ORDER BY t.Name;";

        command.Parameters.AddWithValue("$path", photoPath);

        var tags = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            tags.Add(reader.GetString(0));
        }

        return tags;
    }

    public async Task<IReadOnlyList<TaggedPhoto>> SearchPhotosByTagAsync(string tagPattern, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(databaseContext.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = @"
SELECT p.Id, p.Path, p.CaptureDate,
       GROUP_CONCAT(t.Name, ',') AS Tags
FROM Photos p
JOIN PhotoTags pt ON pt.PhotoId = p.Id
JOIN Tags t ON t.Id = pt.TagId
WHERE t.Name LIKE $pattern
GROUP BY p.Id, p.Path, p.CaptureDate
ORDER BY p.CaptureDate DESC;";

        command.Parameters.AddWithValue("$pattern", $"%{tagPattern}%");

        var result = new List<TaggedPhoto>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var tagCsv = reader.IsDBNull(3) ? string.Empty : reader.GetString(3);
            result.Add(new TaggedPhoto
            {
                PhotoId = reader.GetInt64(0),
                Path = reader.GetString(1),
                CaptureDate = DateTime.Parse(reader.GetString(2), null, System.Globalization.DateTimeStyles.RoundtripKind),
                Tags = tagCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            });
        }

        return result;
    }

    private static async Task<long?> GetPhotoIdByPathAsync(SqliteConnection connection, string path, CancellationToken cancellationToken)
    {
        var command = connection.CreateCommand();
        command.CommandText = "SELECT Id FROM Photos WHERE Path = $path;";
        command.Parameters.AddWithValue("$path", path);

        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value is null ? null : (long)(value);
    }

    private static async Task<long> EnsureTagAsync(SqliteConnection connection, string tagName, CancellationToken cancellationToken)
    {
        var insert = connection.CreateCommand();
        insert.CommandText = @"
INSERT INTO Tags(Name)
VALUES ($name)
ON CONFLICT(Name) DO NOTHING;";

        insert.Parameters.AddWithValue("$name", tagName.Trim());
        await insert.ExecuteNonQueryAsync(cancellationToken);

        var select = connection.CreateCommand();
        select.CommandText = "SELECT Id FROM Tags WHERE Name = $name;";
        select.Parameters.AddWithValue("$name", tagName.Trim());

        return (long)(await select.ExecuteScalarAsync(cancellationToken)
            ?? throw new InvalidOperationException("Tag lookup failed."));
    }
}


