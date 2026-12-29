using System.Text;

namespace MidnightDesktop;

internal static class AppLog
{
    internal static readonly string DirectoryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MidnightDesktop");
    internal static readonly string FilePath = Path.Combine(DirectoryPath, "midnight.log");

    internal static void Write(string message)
    {
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            File.AppendAllText(FilePath,
                $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} [{Environment.ProcessId}] {message}{Environment.NewLine}",
                Encoding.UTF8);
        }
        catch { /* A logging failure must never hide the original error. */ }
    }
}
