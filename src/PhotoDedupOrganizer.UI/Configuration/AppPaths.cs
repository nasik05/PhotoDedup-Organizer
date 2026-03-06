using System.IO;
namespace PhotoDedupOrganizer.UI.Configuration;

public static class AppPaths
{
    public static string AppDataDir
    {
        get
        {
            try
            {
                var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!string.IsNullOrWhiteSpace(local))
                {
                    var dir = Path.Combine(local, "PhotoDedupOrganizer");
                    Directory.CreateDirectory(dir);
                    return dir;
                }
            }
            catch
            {
            }

            var fallback = Path.Combine(Directory.GetCurrentDirectory(), ".appdata");
            Directory.CreateDirectory(fallback);
            return fallback;
        }
    }

    public static string DatabasePath => Path.Combine(AppDataDir, "photo-tags.db");
    public static string SettingsPath => Path.Combine(AppDataDir, "settings.json");
    public static string OperationLogPath => Path.Combine(AppDataDir, "operations.log");
}


