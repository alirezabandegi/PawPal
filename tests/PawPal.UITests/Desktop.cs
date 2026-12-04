// SPDX-License-Identifier: Apache-2.0
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using PawPal.Core;

namespace PawPal.UITests;

internal static class Desktop
{
    internal const int Layered = 0x00080000;
    internal const int NoActivate = 0x08000000;
    internal const int ToolWindow = 0x00000080;
    internal const int Transparent = 0x00000020;
    private const int ExtendedStyle = -20;

    internal static Bitmap CaptureWindow(nint handle, PixelRect bounds, bool windowOnly = false)
    {
        if (handle == 0)
            throw new InvalidOperationException("The dashboard window is unavailable.");
        var bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format24bppRgb);
        try
        {
            using var graphics = Graphics.FromImage(bitmap);
            if (!windowOnly && GetForegroundWindow() == handle)
            {
                graphics.CopyFromScreen(bounds.X, bounds.Y, 0, 0, new Size(bounds.Width, bounds.Height));
            }
            else
            {
                nint context = graphics.GetHdc();
                try
                {
                    if (!PrintWindow(handle, context, 2))
                        throw new Win32Exception(Marshal.GetLastPInvokeError(), "The dashboard could not be captured.");
                }
                finally
                {
                    graphics.ReleaseHdc(context);
                }
            }
            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }

    internal static byte[] PngBytes(Bitmap bitmap)
    {
        using var output = new MemoryStream();
        bitmap.Save(output, ImageFormat.Png);
        return output.ToArray();
    }

    internal static bool ClientAnimationsEnabled()
    {
        if (!GetSystemParameter(0x1042, 0, out int enabled, 0))
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        return enabled != 0;
    }

    internal static void SetClientAnimations(bool enabled)
    {
        if (!SetSystemParameter(0x1043, 0, enabled ? 1 : 0, 0x02))
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        if (ClientAnimationsEnabled() != enabled)
            throw new InvalidOperationException("Windows did not apply the client animation setting.");
    }

    internal static nint FindVisibleWindow(int processId, string title)
    {
        nint match = 0;
        var text = new StringBuilder(128);
        EnumWindows((window, _) =>
        {
            GetWindowThreadProcessId(window, out uint owner);
            if (owner == processId && IsWindowVisible(window))
            {
                GetWindowText(window, text, text.Capacity);
                if (text.ToString() == title)
                {
                    match = window;
                    return false;
                }
            }

            return true;
        }, 0);
        return match;
    }

    internal static PixelRect Bounds(nint window)
    {
        if (!GetWindowRect(window, out var rect))
            throw new Win32Exception(Marshal.GetLastPInvokeError());

        return new(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
    }

    internal static bool HasStyles(nint window, int styles) =>
        (GetWindowLong(window, ExtendedStyle) & styles) == styles;

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [return: MarshalAs(UnmanagedType.Bool)]
    private delegate bool EnumWindowsCallback(nint window, nint parameter);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PrintWindow(nint window, nint context, int flags);

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemParameter(int action, int parameter, out int value, int flags);

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetSystemParameter(int action, int parameter, nint value, int flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsCallback callback, nint parameter);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint processId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(nint window);

    [DllImport("user32.dll", EntryPoint = "GetWindowTextW", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint window, StringBuilder title, int capacity);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint window, int index);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(nint window, out Rect rect);
}
