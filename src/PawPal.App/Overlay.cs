// SPDX-License-Identifier: Apache-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PawPal.Core;
using PawPal.Engine;
using PawPal.Windows;

namespace PawPal;

internal sealed class Overlay : Window
{
    private readonly Image sprite = new() { Stretch = Stretch.Fill };
    private PixelRect? position;
    private bool clickThrough;
    private bool topmost;

    private Point? dragStart;
    public System.Action<int>? PlayAt { get; init; }

    public Overlay(System.Action open, bool furniture = false, string? title = null)
    {
        Title = title ?? (furniture ? "PawPal habitat furniture" : "PawPal companion");
        ShowInTaskbar = false;
        ShowActivated = false;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Width = Height = 48;
        RenderOptions.SetBitmapScalingMode(sprite, BitmapScalingMode.NearestNeighbor);
        var menu = new ContextMenu();
        var item = new MenuItem { Header = "_Open PawPal" };
        item.Click += (_, _) => open();
        menu.Items.Add(item);
        sprite.ContextMenu = menu;
        sprite.MouseLeftButtonDown += (_, eventArgs) =>
        {
            if (PlayAt is null || clickThrough)
                return;
            dragStart = sprite.PointToScreen(eventArgs.GetPosition(sprite));
            sprite.CaptureMouse();
        };
        sprite.MouseLeftButtonUp += (_, eventArgs) =>
        {
            if (dragStart is not { } start)
                return;
            var end = sprite.PointToScreen(eventArgs.GetPosition(sprite));
            dragStart = null;
            sprite.ReleaseMouseCapture();
            if (System.Math.Abs(end.X - start.X) >= 5 || System.Math.Abs(end.Y - start.Y) >= 5)
                PlayAt?.Invoke((int)end.X);
            else
                open();
        };
        sprite.LostMouseCapture += (_, _) => dragStart = null;
        Content = sprite;
        SourceInitialized += (_, _) =>
        {
            DesktopWindows.SetOverlayStyle(this, clickThrough);
            DesktopWindows.SetTopmost(this, topmost);
            if (position is { } first)
                DesktopWindows.Place(this, first);
        };
        DpiChanged += (_, _) => position = null;
    }

    private (ImageSource Image, Accessory Accessory)? costume;

    public void Render(Preferences settings, PixelRect bounds, Activity activity, int frame, bool facingLeft)
    {
        var image = Sprites.Get(settings.Species, activity, frame, settings.Coat);
        if (costume != (image, settings.Life.Accessory))
        {
            costume = (image, settings.Life.Accessory);
            if (settings.Life.Accessory == Accessory.None)
                sprite.Source = image;
            else
            {
                var art = new DrawingGroup();
                art.Children.Add(new ImageDrawing(image, new Rect(0, 0, 48, 48)));
                var color = settings.Life.Accessory == Accessory.Bandana ? Brushes.MediumAquamarine : Brushes.Orchid;
                var shape = settings.Life.Accessory == Accessory.Bandana
                    ? Geometry.Parse("M24,34 L32,35 26,41 Z")
                    : new RectangleGeometry(new Rect(23, 33, 7, 2));
                art.Children.Add(new GeometryDrawing(color, null, shape));
                art.Freeze();
                sprite.Source = new DrawingImage(art);
            }
        }
        if (sprite.RenderTransform is not ScaleTransform previous || (previous.ScaleX < 0) != facingLeft)
        {
            sprite.RenderTransformOrigin = new Point(.5, .5);
            sprite.RenderTransform = new ScaleTransform(facingLeft ? -1 : 1, 1);
        }

        ShowAt(bounds, settings.ClickThrough, settings.AlwaysOnTop);
    }

    private HabitatItem drawnItem;

    public void RenderFurniture(PixelRect bounds, HabitatItem item, bool alwaysOnTop)
    {
        if (drawnItem != item)
        {
            var drawing = new DrawingGroup();
            var cushion = item == HabitatItem.Cushion;
            var baseColor = cushion ? Color.FromRgb(129, 83, 153) : Color.FromRgb(131, 79, 46);
            var highlight = cushion ? Color.FromRgb(201, 150, 218) : Color.FromRgb(206, 154, 97);
            drawing.Children.Add(new GeometryDrawing(new SolidColorBrush(baseColor), null,
                new RectangleGeometry(new Rect(0, 0, 56, 28), cushion ? 14 : 6, cushion ? 14 : 6)));
            drawing.Children.Add(new GeometryDrawing(new SolidColorBrush(highlight), null,
                new RectangleGeometry(new Rect(5, 5, 46, 7), 3, 3)));
            Geometry detail = item switch
            {
                HabitatItem.ScratchingPost => Geometry.Parse("M16,24 L16,2 28,2 28,20 43,20 43,24 Z"),
                HabitatItem.WindowPerch => Geometry.Parse("M14,2 L43,2 43,24 14,24 Z M18,6 L39,6 39,20 18,20 Z"),
                HabitatItem.DogBed => new RectangleGeometry(new Rect(9, 8, 38, 13), 6, 6),
                HabitatItem.ToyBasket => new EllipseGeometry(new Point(34, 10), 8, 8),
                _ => Geometry.Empty
            };
            drawing.Children.Add(new GeometryDrawing(Brushes.MediumAquamarine, null, detail));
            drawing.Freeze();
            sprite.Source = new DrawingImage(drawing);
            drawnItem = item;
        }
        ShowAt(bounds, true, alwaysOnTop);
    }

    public void Say(string text)
    {
        if (!IsVisible)
            return;
        var bubble = new System.Windows.Controls.Primitives.Popup
        {
            Child = new Border
            {
                Padding = new Thickness(10, 5, 10, 5), Background = Brushes.Lavender,
                CornerRadius = new CornerRadius(8),
                Child = new TextBlock { Text = text, Foreground = Brushes.Black }
            },
            PlacementTarget = sprite, Placement = System.Windows.Controls.Primitives.PlacementMode.Top,
            AllowsTransparency = true, IsHitTestVisible = false, IsOpen = true
        };
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = System.TimeSpan.FromSeconds(3) };
        timer.Tick += (_, _) => { timer.Stop(); bubble.IsOpen = false; };
        timer.Start();
    }

    private Species? toySpecies;

    public void RenderToy(PixelRect bounds, Species species, bool alwaysOnTop)
    {
        if (species != toySpecies)
        {
            toySpecies = species;
            Geometry shape = species == Species.Dog
                ? new EllipseGeometry(new Point(8, 8), 7, 7)
                : Geometry.Parse("M1,15 L7,3 15,0 13,7 1,15 Z");
            var image = new DrawingImage(new GeometryDrawing(Brushes.MediumAquamarine, null, shape));
            image.Freeze();
            sprite.Source = image;
        }
        ShowAt(bounds, true, alwaysOnTop);
    }

    private void ShowAt(PixelRect bounds, bool passThrough, bool alwaysOnTop)
    {
        bool updateInput = clickThrough != passThrough;
        bool updateTop = topmost != alwaysOnTop;
        clickThrough = passThrough;
        topmost = alwaysOnTop;
        bool moved = position != bounds;
        position = bounds;
        if (!IsVisible)
        {
            Show();
            DesktopWindows.SetOverlayStyle(this, clickThrough);
            DesktopWindows.SetTopmost(this, topmost);
            DesktopWindows.Place(this, bounds);
        }
        else
        {
            if (updateInput)
                DesktopWindows.SetOverlayStyle(this, clickThrough);
            if (updateTop)
                DesktopWindows.SetTopmost(this, topmost);
            if (moved)
                DesktopWindows.Place(this, bounds);
        }
    }
}
