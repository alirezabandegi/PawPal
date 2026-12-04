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

    public Overlay(System.Action open, bool furniture = false)
    {
        Title = furniture ? "PawPal habitat furniture" : "PawPal companion";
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

    public void Render(Preferences settings, PixelRect bounds, Activity activity, int frame, bool facingLeft)
    {
        var image = Sprites.Get(settings.Species, activity, frame, settings.Coat);
        if (!ReferenceEquals(sprite.Source, image))
            sprite.Source = image;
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
            if (!cushion)
                drawing.Children.Add(new GeometryDrawing(Brushes.MediumAquamarine, null,
                    new EllipseGeometry(new Point(34, 10), 8, 8)));
            drawing.Freeze();
            sprite.Source = new DrawingImage(drawing);
            drawnItem = item;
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
