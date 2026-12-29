using System.Threading;
using System.Reflection;

namespace MidnightDesktop;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        AppLog.Write("Midnight Desktop 1.1 entered Main");
        if (args.Length == 1 && args[0] == "--self-test")
        {
            try
            {
                using Stream image = Assembly.GetExecutingAssembly()
                    .GetManifestResourceStream("MidnightDesktop.DefaultWallpaper")
                    ?? throw new InvalidOperationException("Embedded image missing");
                if (image.Length < 1_000_000) throw new InvalidOperationException("Embedded image is incomplete");
                AppLog.Write("Self-test passed");
            }
            catch (Exception ex)
            {
                AppLog.Write("Self-test failed: " + ex);
                Environment.ExitCode = 1;
            }
            return;
        }
        if (args.Length == 1 && args[0] == "--sync-self-test")
        {
            try
            {
                new WallpaperSync().UpdateAsync(CancellationToken.None).GetAwaiter().GetResult();
                if (!File.Exists(WallpaperSource.GitHubImagePath))
                    throw new InvalidOperationException("Downloaded image missing");
                AppLog.Write("Sync self-test passed");
            }
            catch (Exception ex)
            {
                AppLog.Write("Sync self-test failed: " + ex);
                Environment.ExitCode = 1;
            }
            return;
        }
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            AppLog.Write("Unhandled: " + e.ExceptionObject);
        Application.ThreadException += (_, e) => AppLog.Write("UI exception: " + e.Exception);

        try
        {
            using var instance = new Mutex(true, @"Local\MidnightDesktop_1", out bool first);
            if (!first)
            {
                MessageBox.Show("Midnight Desktop đang chạy trong khay hệ thống.", "Midnight Desktop",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Application.Run(new MidnightContext());
            AppLog.Write("Application exited normally");
        }
        catch (Exception ex)
        {
            AppLog.Write("Startup failed: " + ex);
            MessageBox.Show("Không mở được Midnight Desktop. Xem nhật ký tại:\n" + AppLog.FilePath +
                "\n\n" + ex.Message, "Midnight Desktop", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
