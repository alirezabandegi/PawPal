// SPDX-License-Identifier: Apache-2.0
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using PawPal.Core;

namespace PawPal.Windows;

public sealed record DesktopMonitor(string Device, PixelRect WorkArea, bool Primary)
{
    public string Label => $"{Device.Replace(@"\\.\", "")} · {WorkArea.Width} × {WorkArea.Height}"
        + (Primary ? " · Primary" : "");
}

public static partial class DesktopWindows
{
    private const int ExtendedStyle = -20;
    private const int ToolWindow = 0x80;
    private const int NoActivate = 0x08000000;
    private const int Transparent = 0x20;
    private const uint NoSize = 0x0001;
    private const uint NoMove = 0x0002;
    private const uint NoZOrder = 0x0004;
    private const uint NoActivatePosition = 0x0010;
    private const uint FrameChanged = 0x0020;
    private const uint NoOwnerZOrder = 0x0200;
    private static readonly nint Topmost = new(-1);
    private static readonly nint NotTopmost = new(-2);

    public static void SetOverlayStyle(Window window, bool clickThrough)
    {
        nint handle = new WindowInteropHelper(window).Handle;
        int original = GetWindowLong(handle, ExtendedStyle);
        int updated = clickThrough
            ? original | ToolWindow | NoActivate | Transparent
            : (original | ToolWindow | NoActivate) & ~Transparent;

        if (updated != original)
        {
            Marshal.SetLastPInvokeError(0);
            if (SetWindowLong(handle, ExtendedStyle, updated) == 0 && Marshal.GetLastPInvokeError() != 0)
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            Position(handle, 0, default, NoSize | NoMove | NoZOrder | FrameChanged);
        }
    }

    public static void SetTopmost(Window window, bool topmost) =>
        Position(new WindowInteropHelper(window).Handle, topmost ? Topmost : NotTopmost,
            default, NoSize | NoMove);

    public static void Place(Window window, PixelRect area) =>
        Position(new WindowInteropHelper(window).Handle, 0, area, NoZOrder);

    private static void Position(nint handle, nint after, PixelRect area, uint flags)
    {
        if (!SetWindowPos(handle, after, area.X, area.Y, area.Width, area.Height,
                flags | NoActivatePosition | NoOwnerZOrder))
            throw new Win32Exception(Marshal.GetLastPInvokeError());
    }

    public static IReadOnlyList<DesktopMonitor> GetMonitors()
    {
        var monitors = new List<DesktopMonitor>();
        bool AddMonitor(nint monitor, nint dc, nint rect, nint state)
        {
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>(), Device = "" };
            if (GetMonitorInfo(monitor, ref info))
            {
                monitors.Add(new(info.Device, new(info.Work.Left, info.Work.Top,
                    info.Work.Right - info.Work.Left, info.Work.Bottom - info.Work.Top), (info.Flags & 1) != 0));
            }
            return true;
        }

        EnumDisplayMonitors(0, 0, AddMonitor, 0);
        return monitors.OrderByDescending(monitor => monitor.Primary)
            .ThenBy(monitor => monitor.Device, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfo
    {
        public int Size;
        public Rect Monitor;
        public Rect Work;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string Device;
    }

    private delegate bool MonitorCallback(nint monitor, nint dc, nint rect, nint state);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(nint dc, nint clip, MonitorCallback callback, nint state);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
    private static partial int GetWindowLong(nint window, int index);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
    private static partial int SetWindowLong(nint window, int index, int value);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);


    public static (string Process, bool Fullscreen) Foreground()
    {
        nint foregroundWindow = GetForegroundWindow();
        if (foregroundWindow == 0)
        {
            return (Process: "", Fullscreen: false);
        }
        GetWindowThreadProcessId(foregroundWindow, out var process);
        if (process == Environment.ProcessId || process == 0)
        {
            return (Process: "", Fullscreen: false);
        }
        string processName;
        try
        {
            using Process process2 = Process.GetProcessById((int)process);
            processName = process2.ProcessName;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return (Process: "", Fullscreen: false);
        }
        if (processName.Equals("explorer", StringComparison.OrdinalIgnoreCase) || !GetWindowRect(foregroundWindow, out var rect))
        {
            return (Process: processName, Fullscreen: false);
        }
        MonitorInfo info = new MonitorInfo
        {
            Size = Marshal.SizeOf<MonitorInfo>(),
            Device = ""
        };
        if (!GetMonitorInfo(MonitorFromWindow(foregroundWindow, 2u), ref info))
        {
            return (Process: processName, Fullscreen: false);
        }
        Rect monitor = info.Monitor;
        bool item = Math.Abs(rect.Left - monitor.Left) <= 8 && Math.Abs(rect.Top - monitor.Top) <= 8 && Math.Abs(rect.Right - monitor.Right) <= 8 && Math.Abs(rect.Bottom - monitor.Bottom) <= 8;
        return (Process: processName, Fullscreen: item);
    }

    public static bool RegisterShortcut(nint window, int id, uint key)
    {
        return RegisterHotKey(window, id, 16387u, key);
    }

    public static void UnregisterShortcut(nint window, int id)
    {
        UnregisterHotKey(window, id);
    }

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint process);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint window, out Rect rect);

    [DllImport("user32.dll")]
    private static extern nint MonitorFromWindow(nint window, uint flags);

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint key);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(nint window, int id);
}
