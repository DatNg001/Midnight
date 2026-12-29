using System.ComponentModel;
using System.Runtime.InteropServices;

namespace MidnightDesktop;

internal static class NativeDesktop
{
    internal const int GwlStyle = -16;
    internal const uint WsPopup = 0x80000000;
    internal const uint WsChild = 0x40000000;
    internal const int WsExToolWindow = 0x00000080;
    internal const int WsExNoActivate = 0x08000000;
    internal const int WsExLayered = 0x00080000;
    internal const int WsExTransparent = 0x00000020;
    internal const uint SwpNoSize = 0x0001;
    internal const uint SwpNoMove = 0x0002;
    internal const uint SwpNoActivate = 0x0010;
    internal const uint SwpFrameChanged = 0x0020;
    internal const uint SwpShowWindow = 0x0040;
    internal static readonly IntPtr HwndBottom = new(1);

    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect { internal int Left, Top, Right, Bottom; }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern IntPtr FindWindow(string? className, string? title);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string? className, string? title);

    internal delegate bool EnumWindowsProc(IntPtr window, IntPtr state);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool EnumWindows(EnumWindowsProc callback, IntPtr state);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr wParam,
        IntPtr lParam, uint flags, uint timeout, out IntPtr result);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern IntPtr SetParent(IntPtr child, IntPtr parent);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    internal static extern IntPtr GetWindowLongPtr(IntPtr window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    internal static extern IntPtr SetWindowLongPtr(IntPtr window, int index, IntPtr value);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetLayeredWindowAttributes(IntPtr window, uint colorKey,
        byte alpha, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y,
        int width, int height, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetWindowRect(IntPtr window, out Rect rect);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool IsWindow(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool ShowWindow(IntPtr window, int command);

    [DllImport("kernel32.dll")]
    internal static extern void SetLastError(uint code);

    internal sealed record Layer(IntPtr Parent, IntPtr IconView, IntPtr SystemWallpaper);

    internal static Layer FindLayer()
    {
        IntPtr progman = FindWindow("Progman", null);
        if (progman == IntPtr.Zero)
            throw new InvalidOperationException("Explorer chưa tạo cửa sổ Progman.");

        // Explorer uses a private message to raise its desktop. It is not a Windows API contract.
        IntPtr dispatched = SendMessageTimeout(progman, 0x052C, new IntPtr(0xD), new IntPtr(1),
            0x0002, 500, out _);
        AppLog.Write($"Explorer desktop message dispatched={dispatched != IntPtr.Zero}");

        IntPtr iconView = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
        if (iconView != IntPtr.Zero)
        {
            IntPtr wallpaper = FindWindowEx(progman, IntPtr.Zero, "WorkerW", null);
            AppLog.Write($"Desktop layout: modern, worker={wallpaper != IntPtr.Zero}");
            return new Layer(progman, iconView, wallpaper);
        }

        IntPtr iconHost = IntPtr.Zero;
        EnumWindowsProc search = (window, _) =>
        {
            IntPtr view = FindWindowEx(window, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (view == IntPtr.Zero) return true;
            iconView = view;
            iconHost = window;
            return false;
        };
        EnumWindows(search, IntPtr.Zero);
        if (iconHost == IntPtr.Zero)
            throw new InvalidOperationException("Không tìm thấy lớp biểu tượng desktop của Explorer.");

        IntPtr behindIcons = FindWindowEx(IntPtr.Zero, iconHost, "WorkerW", null);
        if (behindIcons == IntPtr.Zero)
            throw new InvalidOperationException("Explorer không cung cấp lớp nền phía sau biểu tượng desktop.");
        AppLog.Write("Desktop layout: classic WorkerW");
        return new Layer(behindIcons, IntPtr.Zero, IntPtr.Zero);
    }

    internal static void ThrowLastError(string action)
    {
        int code = Marshal.GetLastWin32Error();
        throw new Win32Exception(code, $"{action} thất bại (Win32 {code}).");
    }
}
