// SPDX-License-Identifier: Apache-2.0
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using PawPal.Core;
using PawPal.Windows;

namespace PawPal;

internal partial class HabitatEditor : Window
{
    private enum DragMode { None, Draw, Move, NorthWest, NorthEast, SouthWest, SouthEast }

    private readonly DesktopMonitor monitor;
    private readonly int spritePixels;
    private readonly Rectangle[] handles = new Rectangle[4];
    private PixelRect region;
    private PixelRect original;
    private Point anchor;
    private DragMode drag;

    public PixelRect Region => region;

    public HabitatEditor(DesktopMonitor monitor, PixelRect startingRegion, Preferences preferences)
    {
        this.monitor = monitor;
        spritePixels = Habitat.SpriteSize * preferences.SpriteScale;
        region = startingRegion.FitInside(monitor.WorkArea);
        InitializeComponent();
        Preview.Source = Sprites.Get(preferences.Species, coat: preferences.Coat, style: preferences.PetStyle);
        for (int i = 0; i < handles.Length; i++)
        {
            handles[i] = new Rectangle
            {
                Fill = (Brush)FindResource("Accent"),
                Stroke = (Brush)FindResource("Panel"),
                StrokeThickness = 1,
                RadiusX = 2,
                RadiusY = 2,
                Width = 12,
                Height = 12,
                IsHitTestVisible = false
            };
            Surface.Children.Add(handles[i]);
        }
    }

    private void PlaceOnMonitor(object? sender, EventArgs e) => DesktopWindows.Place(this, monitor.WorkArea);

    private void EditorLoaded(object sender, RoutedEventArgs e)
    {
        Dispatcher.InvokeAsync(() =>
        {
            if (!IsVisible)
                return;

            // WPF lays out the editor in device-independent units after its HWND moves to the target display.
            var dpi = VisualTreeHelper.GetDpi(this);
            Width = monitor.WorkArea.Width / dpi.DpiScaleX;
            Height = monitor.WorkArea.Height / dpi.DpiScaleY;
            DesktopWindows.Place(this, monitor.WorkArea);
            Surface.Focus();
            Draw();
        }, DispatcherPriority.Loaded);
    }

    private void Draw()
    {
        Point topLeft = Surface.PointFromScreen(new Point(region.X, region.Y));
        Point bottomRight = Surface.PointFromScreen(new Point(region.Right, region.Bottom));
        Point spriteTopLeft = Surface.PointFromScreen(
            new Point(region.X, region.Bottom - spritePixels));
        Point spriteBottomRight = Surface.PointFromScreen(
            new Point(region.X + spritePixels, region.Bottom));
        Canvas.SetLeft(Boundary, topLeft.X);
        Canvas.SetTop(Boundary, topLeft.Y);
        Boundary.Width = Math.Max(0, bottomRight.X - topLeft.X);
        Boundary.Height = Math.Max(0, bottomRight.Y - topLeft.Y);
        bool valid = Habitat.IsUsable(region);
        Canvas.SetLeft(Preview, spriteTopLeft.X);
        Canvas.SetTop(Preview, spriteTopLeft.Y);
        Preview.Width = spriteBottomRight.X - spriteTopLeft.X;
        Preview.Height = spriteBottomRight.Y - spriteTopLeft.Y;
        Preview.Visibility = valid ? Visibility.Visible : Visibility.Hidden;
        SaveRegion.IsEnabled = valid;
        Dimensions.Text = valid ? $"{region.Width} × {region.Height} px"
            : $"Choose at least {Habitat.MinimumWidth} × {Habitat.MinimumHeight} px.";
        PlaceHandle(handles[0], topLeft.X, topLeft.Y);
        PlaceHandle(handles[1], bottomRight.X, topLeft.Y);
        PlaceHandle(handles[2], topLeft.X, bottomRight.Y);
        PlaceHandle(handles[3], bottomRight.X, bottomRight.Y);
    }

    private static void PlaceHandle(Rectangle handle, double x, double y)
    {
        Canvas.SetLeft(handle, x - handle.Width / 2);
        Canvas.SetTop(handle, y - handle.Height / 2);
    }

    private void StartDrag(object sender, MouseButtonEventArgs e)
    {
        var local = e.GetPosition(Surface);
        drag = DragMode.Draw;
        for (int i = 0; i < handles.Length; i++)
        {
            var handle = handles[i];
            if (new Rect(Canvas.GetLeft(handle) - 3, Canvas.GetTop(handle) - 3, 18, 18).Contains(local))
            {
                drag = DragMode.NorthWest + i;
                break;
            }
        }
        anchor = Surface.PointToScreen(local);
        original = region;
        if (drag == DragMode.Draw && region.Contains(new((int)anchor.X, (int)anchor.Y, 1, 1)))
            drag = DragMode.Move;
        Surface.Focus();
        Surface.CaptureMouse();
        e.Handled = true;
    }

    private void MoveDrag(object sender, MouseEventArgs e)
    {
        if (drag == DragMode.None)
            return;

        var work = monitor.WorkArea;
        Point cursor = Surface.PointToScreen(e.GetPosition(Surface));
        int x = Math.Clamp((int)Math.Round(cursor.X), work.X, work.Right);
        int y = Math.Clamp((int)Math.Round(cursor.Y), work.Y, work.Bottom);
        int dx = x - (int)Math.Round(anchor.X);
        int dy = y - (int)Math.Round(anchor.Y);
        region = drag switch
        {
            DragMode.Move => (original with { X = original.X + dx, Y = original.Y + dy }).FitInside(work),
            DragMode.NorthWest => Resize(work, -1, -1, dx, dy),
            DragMode.NorthEast => Resize(work, 1, -1, dx, dy),
            DragMode.SouthWest => Resize(work, -1, 1, dx, dy),
            DragMode.SouthEast => Resize(work, 1, 1, dx, dy),
            _ => PixelRect.FromCorners((int)anchor.X, (int)anchor.Y, x, y).FitInside(work)
        };
        Draw();
    }

    private PixelRect Resize(PixelRect work, int horizontal, int vertical, int dx, int dy)
    {
        int left = horizontal < 0
            ? Math.Clamp(original.X + dx, work.X, original.Right - Habitat.MinimumWidth) : original.X;
        int right = horizontal > 0
            ? Math.Clamp(original.Right + dx, original.X + Habitat.MinimumWidth, work.Right) : original.Right;
        int top = vertical < 0
            ? Math.Clamp(original.Y + dy, work.Y, original.Bottom - Habitat.MinimumHeight) : original.Y;
        int bottom = vertical > 0
            ? Math.Clamp(original.Bottom + dy, original.Y + Habitat.MinimumHeight, work.Bottom) : original.Bottom;
        return new(left, top, right - left, bottom - top);
    }

    private void EndDrag(object sender, MouseEventArgs e)
    {
        if (drag == DragMode.None)
            return;
        drag = DragMode.None;
        Surface.ReleaseMouseCapture();
        if (!Habitat.IsUsable(region))
            region = original;
        Draw();
    }

    private void KeyPressed(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Surface.IsKeyboardFocused && Habitat.IsUsable(region))
        {
            DialogResult = true;
            return;
        }
        if (!Surface.IsKeyboardFocused)
            return;
        int dx = e.Key == Key.Left ? -8 : e.Key == Key.Right ? 8 : 0;
        int dy = e.Key == Key.Up ? -8 : e.Key == Key.Down ? 8 : 0;
        if (dx == 0 && dy == 0)
            return;

        var work = monitor.WorkArea;
        original = region;
        region = (Keyboard.Modifiers & ModifierKeys.Shift) == 0
            ? (region with { X = region.X + dx, Y = region.Y + dy }).FitInside(work)
            : Resize(work, 1, 1, dx, dy);
        Draw();
        e.Handled = true;
    }

    private void Accept(object sender, RoutedEventArgs e) => DialogResult = true;
}
