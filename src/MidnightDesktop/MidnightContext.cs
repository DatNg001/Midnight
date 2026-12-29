using System.Diagnostics;
using System.Drawing.Imaging;

namespace MidnightDesktop;

internal sealed class MidnightContext : ApplicationContext
{
    private readonly NotifyIcon tray;
    private readonly ContextMenuStrip menu;
    private readonly System.Windows.Forms.Timer checkTimer;
    private readonly ToolStripMenuItem githubItem;
    private readonly WallpaperSync synchronizer = new();
    private readonly CancellationTokenSource stoppingToken = new();
    private WallpaperForm? background;
    private bool useGitHub;
    private bool syncing;
    private bool visible = true;
    private bool stopping;
    private DateTime nextRetry = DateTime.MinValue;
    private DateTime nextSync = DateTime.MinValue;

    internal MidnightContext()
    {
        useGitHub = WallpaperSource.UseGitHub();
        menu = new ContextMenuStrip();
        menu.Items.Add("Đổi ảnh từ máy...", null, (_, _) => ChooseImage());
        githubItem = new ToolStripMenuItem("Ảnh từ GitHub (tự cập nhật)") { Checked = useGitHub };
        githubItem.Click += (_, _) => UseGitHubImage();
        menu.Items.Add(githubItem);
        menu.Items.Add("Đồng bộ GitHub ngay", null, (_, _) => _ = SyncRemoteAsync(true));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Ẩn / hiện Midnight", null, (_, _) => Toggle());
        menu.Items.Add("Thử kết nối lại desktop", null, (_, _) => TryStart(true));
        menu.Items.Add("Mở nhật ký", null, (_, _) => OpenLog());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Thoát", null, (_, _) => ExitThread());

        Icon icon;
        try { icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application; }
        catch { icon = SystemIcons.Application; }
        tray = new NotifyIcon
        {
            Icon = icon,
            Text = "Midnight Desktop",
            ContextMenuStrip = menu,
            Visible = true
        };
        tray.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) menu.Show(Cursor.Position);
        };

        checkTimer = new System.Windows.Forms.Timer { Interval = 2000 };
        checkTimer.Tick += (_, _) => WatchDesktop();
        // The context and tray remain alive even if Explorer refuses the desktop layer.
        TryStart(true);
        checkTimer.Start();
    }

    private void TryStart(bool reportFailure)
    {
        if (stopping) return;
        try
        {
            background?.Dispose();
            background = new WallpaperForm();
            background.LoadPreferredImage(useGitHub);
            background.AttachAndReveal();
            visible = true;
            nextRetry = DateTime.MinValue;
            AppLog.Write("Wallpaper is active");
        }
        catch (Exception ex)
        {
            AppLog.Write("Desktop attach failed: " + ex);
            background?.Dispose();
            background = null;
            nextRetry = DateTime.UtcNow.AddSeconds(15);
            if (reportFailure)
                MessageBox.Show("Midnight chưa hiển thị được trên desktop. Ứng dụng vẫn ở khay hệ thống.\n" +
                    "Mở nhật ký từ biểu tượng Midnight để xem lỗi.\n\n" + ex.Message,
                    "Midnight Desktop", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void WatchDesktop()
    {
        if (stopping || !visible) return;
        if (useGitHub && !syncing && DateTime.UtcNow >= nextSync)
            _ = SyncRemoteAsync(false);
        if (background is null || background.IsDisposed || !background.IsAttached)
        {
            if (DateTime.UtcNow >= nextRetry) TryStart(false);
            return;
        }
        try { background.KeepVisible(); }
        catch (Exception ex)
        {
            AppLog.Write("Desktop was rebuilt: " + ex.Message);
            if (DateTime.UtcNow >= nextRetry) TryStart(false);
        }
    }

    private async Task SyncRemoteAsync(bool reportResult)
    {
        if (stopping || !useGitHub || syncing) return;
        syncing = true;
        try
        {
            bool updated = await synchronizer.UpdateAsync(stoppingToken.Token);
            if (stopping || !useGitHub) return;
            if (updated)
            {
                if (background is { IsAttached: true }) background.LoadPreferredImage(true);
                else TryStart(false);
            }
            if (reportResult)
                MessageBox.Show(updated ? "Đã cập nhật ảnh từ GitHub." : "Ảnh đã là phiên bản mới nhất.",
                    "Midnight Desktop", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (OperationCanceledException) when (stopping) { }
        catch (Exception ex)
        {
            AppLog.Write("GitHub sync failed: " + ex);
            if (reportResult && !stopping)
                MessageBox.Show("Chưa đồng bộ được ảnh từ GitHub. Ảnh hiện tại vẫn được giữ.\n\n" + ex.Message,
                    "Midnight Desktop", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            syncing = false;
            nextSync = DateTime.UtcNow.AddMinutes(5);
        }
    }

    private void UseGitHubImage()
    {
        try
        {
            WallpaperSource.Save(true);
            useGitHub = true;
            githubItem.Checked = true;
            if (background is { IsAttached: true }) background.LoadPreferredImage(true);
            else TryStart(false);
            nextSync = DateTime.MinValue;
            _ = SyncRemoteAsync(true);
        }
        catch (Exception ex)
        {
            AppLog.Write("Select GitHub wallpaper failed: " + ex);
            MessageBox.Show(ex.Message, "Midnight Desktop", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ChooseImage()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Chọn ảnh Midnight Desktop",
            Filter = "Ảnh PNG/JPG|*.png;*.jpg;*.jpeg|Tất cả tệp|*.*",
            CheckFileExists = true
        };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        try
        {
            Directory.CreateDirectory(AppLog.DirectoryPath);
            string dest = WallpaperSource.LocalImagePath;
            string temp = dest + ".new";
            using (var input = File.OpenRead(dialog.FileName))
            using (var decoded = Image.FromStream(input))
            using (var copy = new Bitmap(decoded))
                copy.Save(temp, ImageFormat.Png);
            File.Move(temp, dest, true);
            WallpaperSource.Save(false);
            useGitHub = false;
            githubItem.Checked = false;
            AppLog.Write("User selected a new wallpaper");
            if (background is { IsAttached: true }) background.LoadPreferredImage(false);
            else TryStart(true);
        }
        catch (Exception ex)
        {
            AppLog.Write("Choose image failed: " + ex);
            MessageBox.Show(ex.Message, "Không đổi được ảnh", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void Toggle()
    {
        visible = !visible;
        if (!visible) background?.Hide();
        else if (background is null || !background.IsAttached) TryStart(true);
        else
        {
            background.Show();
            try { background.KeepVisible(); }
            catch (Exception ex) { AppLog.Write("Show wallpaper failed: " + ex); TryStart(true); }
        }
    }

    private static void OpenLog()
    {
        AppLog.Write("Opening log");
        try
        {
            var start = new ProcessStartInfo("notepad.exe") { UseShellExecute = false };
            start.ArgumentList.Add(AppLog.FilePath);
            Process.Start(start);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message + "\n" + AppLog.FilePath, "Nhật ký Midnight Desktop");
        }
    }

    protected override void ExitThreadCore()
    {
        if (stopping) return;
        stopping = true;
        stoppingToken.Cancel();
        checkTimer.Stop();
        checkTimer.Dispose();
        tray.Visible = false;
        tray.Dispose();
        background?.Dispose();
        menu.Dispose();
        stoppingToken.Dispose();
        base.ExitThreadCore();
    }
}
