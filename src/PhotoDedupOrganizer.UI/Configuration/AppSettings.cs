using PhotoDedupOrganizer.UI.Models;

namespace PhotoDedupOrganizer.UI.Configuration;

public sealed class AppSettings
{
    public bool IsDarkTheme { get; set; }
    public int SimilarThreshold { get; set; } = 8;
    public KeepRule KeepRule { get; set; } = KeepRule.Oldest;
    public List<string> LastFolders { get; set; } = [];
}
