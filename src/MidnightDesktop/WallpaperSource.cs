namespace MidnightDesktop;

internal static class WallpaperSource
{
    internal static string LocalImagePath => Path.Combine(AppLog.DirectoryPath, "wallpaper.png");
    internal static string GitHubImagePath => Path.Combine(AppLog.DirectoryPath, "github-wallpaper.png");
    private static string ModePath => Path.Combine(AppLog.DirectoryPath, "wallpaper-source.txt");

    internal static bool UseGitHub()
    {
        try
        {
            if (File.Exists(ModePath))
                return File.ReadAllText(ModePath).Trim().Equals("github", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) { AppLog.Write("Cannot read wallpaper mode: " + ex.Message); }

        // Preserve a picture chosen with version 1.0 on the first upgrade.
        return !File.Exists(LocalImagePath);
    }

    internal static void Save(bool useGitHub)
    {
        Directory.CreateDirectory(AppLog.DirectoryPath);
        File.WriteAllText(ModePath, useGitHub ? "github" : "local");
    }
}
