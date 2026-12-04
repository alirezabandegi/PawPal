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

    public Overlay(System.Action open)
    {
        Title = "PawPal companion";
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
        sprite.Source = Sprites.Get(settings.Species, activity, frame);
        if (sprite.RenderTransform is not ScaleTransform previous || (previous.ScaleX < 0) != facingLeft)
        {
            sprite.RenderTransformOrigin = new Point(.5, .5);
            sprite.RenderTransform = new ScaleTransform(facingLeft ? -1 : 1, 1);
        }

        bool updateInput = clickThrough != settings.ClickThrough;
        bool updateTop = topmost != settings.AlwaysOnTop;
        clickThrough = settings.ClickThrough;
        topmost = settings.AlwaysOnTop;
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
