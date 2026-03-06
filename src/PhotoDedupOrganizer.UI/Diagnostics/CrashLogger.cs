using System.IO;
using System.Text;
using PhotoDedupOrganizer.UI.Configuration;

namespace PhotoDedupOrganizer.UI.Diagnostics;

public static class CrashLogger
{
    private static readonly object Sync = new();

    public static string LogFilePath
        => Path.Combine(AppPaths.AppDataDir, "logs", "crash.log");

    public static void Log(Exception exception, string source)
    {
        try
        {
            var directory = Path.GetDirectoryName(LogFilePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var sb = new StringBuilder();
            sb.AppendLine("----------------------------------------");
            sb.AppendLine($"UTC: {DateTime.UtcNow:O}");
            sb.AppendLine($"Source: {source}");
            sb.AppendLine($"Message: {exception.Message}");
            sb.AppendLine(exception.ToString());

            lock (Sync)
            {
                File.AppendAllText(LogFilePath, sb.ToString(), Encoding.UTF8);
            }
        }
        catch
        {
        }
    }
}
