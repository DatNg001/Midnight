using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;

namespace MidnightDesktop;

internal sealed class WallpaperForm : Form
{
    private Image? image;
    private NativeDesktop.Layer? layer;

    internal WallpaperForm()
    {
        Text = "Midnight Desktop";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Bounds = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);
        BackColor = Color.Black;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer, true);
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams p = base.CreateParams;
            p.ExStyle |= NativeDesktop.WsExToolWindow | NativeDesktop.WsExNoActivate |
                         NativeDesktop.WsExLayered | NativeDesktop.WsExTransparent;
            return p;
        }
    }

    internal void LoadPreferredImage(bool useGitHub)
    {
        string file = useGitHub ? WallpaperSource.GitHubImagePath : WallpaperSource.LocalImagePath;
        if (File.Exists(file))
        {
            try
            {
                using var source = File.OpenRead(file);
                using var decoded = Image.FromStream(source);
                ReplaceImage(new Bitmap(decoded));
                AppLog.Write(useGitHub ? "Loaded GitHub image" : "Loaded user image");
                return;
            }
            catch (Exception ex) { AppLog.Write("Wallpaper file failed: " + ex.Message); }
        }

        using Stream stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream("MidnightDesktop.DefaultWallpaper")
            ?? throw new InvalidOperationException("Thiếu ảnh mặc định trong ứng dụng.");
        using Image decodedDefault = Image.FromStream(stream);
        ReplaceImage(new Bitmap(decodedDefault));
        AppLog.Write("Loaded embedded default image");
    }

    internal void ReplaceImage(Image next)
    {
        Image? old = image;
        image = next;
        Invalidate();
        old?.Dispose();
    }

    internal void AttachAndReveal()
    {
        NativeDesktop.Layer target = NativeDesktop.FindLayer();
        IntPtr hwnd = Handle; // Create hidden native window. Do not flash a top-level form.
        long oldStyle = NativeDesktop.GetWindowLongPtr(hwnd, NativeDesktop.GwlStyle).ToInt64();
        long childStyle = (oldStyle & ~(long)NativeDesktop.WsPopup) | NativeDesktop.WsChild;
        NativeDesktop.SetLastError(0);
        IntPtr previousStyle = NativeDesktop.SetWindowLongPtr(hwnd, NativeDesktop.GwlStyle,
            new IntPtr(childStyle));
        if (previousStyle == IntPtr.Zero && Marshal.GetLastWin32Error() != 0)
            NativeDesktop.ThrowLastError("Đổi kiểu cửa sổ");

        NativeDesktop.SetLastError(0);
        IntPtr previousParent = NativeDesktop.SetParent(hwnd, target.Parent);
        if (previousParent == IntPtr.Zero && Marshal.GetLastWin32Error() != 0)
            NativeDesktop.ThrowLastError("Gắn cửa sổ vào desktop");

        if (!NativeDesktop.SetLayeredWindowAttributes(hwnd, 0, 255, 0x0002))
            NativeDesktop.ThrowLastError("Bật lớp ảnh");

        layer = target;
        Place();
        Show();
        Place(); // WinForms may update window styles while first showing the form.
        AppLog.Write("Attached; parent=" + target.Parent + ", iconView=" + target.IconView);
    }

    internal bool IsAttached => layer is { } current && NativeDesktop.IsWindow(current.Parent) &&
        IsHandleCreated && NativeDesktop.IsWindow(Handle);

    internal void KeepVisible()
    {
        if (!IsAttached) throw new InvalidOperationException("Lớp desktop đã thay đổi.");
        if (!NativeDesktop.IsWindowVisible(Handle)) NativeDesktop.ShowWindow(Handle, 4);
        Place();
    }

    private void Place()
    {
        if (layer is null) return;
        if (!NativeDesktop.GetWindowRect(layer.Parent, out NativeDesktop.Rect host))
            NativeDesktop.ThrowLastError("Đo kích thước desktop");

        Rectangle screen = Screen.PrimaryScreen?.Bounds ?? Bounds;
        IntPtr after = layer.IconView == IntPtr.Zero
            ? NativeDesktop.HwndBottom : layer.IconView;
        if (!NativeDesktop.SetWindowPos(Handle, after, screen.Left - host.Left, screen.Top - host.Top,
                screen.Width, screen.Height,
                NativeDesktop.SwpNoActivate | NativeDesktop.SwpFrameChanged | NativeDesktop.SwpShowWindow))
            NativeDesktop.ThrowLastError("Đặt ảnh dưới biểu tượng desktop");

        if (layer.SystemWallpaper != IntPtr.Zero && NativeDesktop.IsWindow(layer.SystemWallpaper))
        {
            if (!NativeDesktop.SetWindowPos(layer.SystemWallpaper, Handle, 0, 0, 0, 0,
                    NativeDesktop.SwpNoActivate | NativeDesktop.SwpNoMove | NativeDesktop.SwpNoSize))
                NativeDesktop.ThrowLastError("Đưa hình nền Windows xuống dưới");
        }
    }

    private void OnDisplayChanged(object? sender, EventArgs e)
    {
        if (IsDisposed || !IsAttached) return;
        try { Place(); Invalidate(); }
        catch (Exception ex) { AppLog.Write("Display changed: " + ex); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Color.Black);
        if (image is null || ClientSize.Width < 1 || ClientSize.Height < 1) return;
        double scale = Math.Max((double)ClientSize.Width / image.Width,
                                (double)ClientSize.Height / image.Height);
        float width = (float)(image.Width * scale);
        float height = (float)(image.Height * scale);
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        e.Graphics.DrawImage(image, (ClientSize.Width - width) / 2,
            (ClientSize.Height - height) / 2, width, height);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            image?.Dispose();
        }
        base.Dispose(disposing);
    }
}
