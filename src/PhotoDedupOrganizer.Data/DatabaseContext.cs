namespace PhotoDedupOrganizer.Data;

public sealed class DatabaseContext
{
    public DatabaseContext(string databasePath)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
        {
            throw new ArgumentException("Database path cannot be empty.", nameof(databasePath));
        }

        var folder = Path.GetDirectoryName(databasePath);
        if (!string.IsNullOrWhiteSpace(folder))
        {
            Directory.CreateDirectory(folder);
        }

        ConnectionString = $"Data Source={databasePath}";
    }

    public string ConnectionString { get; }

    public void Initialize()
    {
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection(ConnectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = @"
CREATE TABLE IF NOT EXISTS Photos (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Path TEXT NOT NULL UNIQUE,
    CaptureDate TEXT NOT NULL,
    Width INTEGER NOT NULL,
    Height INTEGER NOT NULL,
    FileSize INTEGER NOT NULL,
    Sha256 TEXT NULL,
    DHash INTEGER NULL
);

CREATE TABLE IF NOT EXISTS Tags (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL UNIQUE COLLATE NOCASE
);

CREATE TABLE IF NOT EXISTS PhotoTags (
    PhotoId INTEGER NOT NULL,
    TagId INTEGER NOT NULL,
    PRIMARY KEY (PhotoId, TagId),
    FOREIGN KEY (PhotoId) REFERENCES Photos(Id) ON DELETE CASCADE,
    FOREIGN KEY (TagId) REFERENCES Tags(Id) ON DELETE CASCADE
);
";

        command.ExecuteNonQuery();
    }
}
