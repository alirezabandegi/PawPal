// SPDX-License-Identifier: Apache-2.0
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PawPal.Core;
using PawPal.Engine;
using PawPal.Windows;

namespace PawPal;

internal sealed class Overlay : Window
{
    private readonly Image sprite = new Image
    {
        Stretch = Stretch.Fill
    };

    private PixelRect? position;

    private bool clickThrough;

    private bool topmost;

    private Point? dragStart;

    private (ImageSource Image, Accessory Accessory, bool Blanket)? costume;

    private (HabitatItem, RoomColor, PetStyle)? drawnItem;

    private (Species, ToyDesign)? toyAppearance;

    public Action? Stroke { get; init; }

    public Action? Blanket { get; init; }

    public Action<int>? PlayAt { get; init; }

    public Overlay(Action open, bool furniture = false, string? title = null)
    {
        Overlay overlay = this;
        base.Title = title ?? (furniture ? "PawPal habitat furniture" : "PawPal companion");
        base.ShowInTaskbar = false;
        base.ShowActivated = false;
        base.WindowStyle = WindowStyle.None;
        base.ResizeMode = ResizeMode.NoResize;
        base.AllowsTransparency = true;
        base.Background = Brushes.Transparent;
        base.Width = (base.Height = 48.0);
        RenderOptions.SetBitmapScalingMode(sprite, BitmapScalingMode.NearestNeighbor);
        ContextMenu contextMenu = new ContextMenu();
        MenuItem menuItem = new MenuItem
        {
            Header = "_Open PawPal"
        };
        menuItem.Click += delegate
        {
            open();
        };
        contextMenu.Items.Add(menuItem);
        if (!furniture && title == null)
        {
            MenuItem menuItem2 = new MenuItem
            {
                Header = "_Tuck under blanket"
            };
            menuItem2.Click += delegate
            {
                overlay.Blanket?.Invoke();
            };
            contextMenu.Items.Add(menuItem2);
            MenuItem menuItem3 = new MenuItem
            {
                Header = "_Pet companion"
            };
            menuItem3.Click += delegate
            {
                overlay.Stroke?.Invoke();
            };
            contextMenu.Items.Add(menuItem3);
        }
        sprite.ContextMenu = contextMenu;
        sprite.MouseLeftButtonDown += delegate(object _, MouseButtonEventArgs eventArgs)
        {
            if (overlay.PlayAt != null && !overlay.clickThrough)
            {
                overlay.dragStart = overlay.sprite.PointToScreen(eventArgs.GetPosition(overlay.sprite));
                overlay.sprite.CaptureMouse();
            }
        };
        sprite.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs eventArgs)
        {
            Point? point = overlay.dragStart;
            if (point.HasValue)
            {
                Point valueOrDefault = point.GetValueOrDefault();
                Point point2 = overlay.sprite.PointToScreen(eventArgs.GetPosition(overlay.sprite));
                overlay.dragStart = null;
                overlay.sprite.ReleaseMouseCapture();
                double num2 = Math.Abs(point2.X - valueOrDefault.X);
                double num3 = Math.Abs(point2.Y - valueOrDefault.Y);
                if (num3 >= 8.0 && num3 > num2 * 1.4)
                {
                    overlay.Stroke?.Invoke();
                }
                else if (num2 >= 5.0 || num3 >= 5.0)
                {
                    overlay.PlayAt?.Invoke((int)point2.X);
                }
                else
                {
                    open();
                }
            }
        };
        sprite.LostMouseCapture += delegate
        {
            overlay.dragStart = null;
        };
        base.Content = sprite;
        base.SourceInitialized += delegate
        {
            DesktopWindows.SetOverlayStyle(overlay, overlay.clickThrough);
            DesktopWindows.SetTopmost(overlay, overlay.topmost);
            PixelRect? pixelRect = overlay.position;
            if (pixelRect.HasValue)
            {
                PixelRect valueOrDefault = pixelRect.GetValueOrDefault();
                DesktopWindows.Place(overlay, valueOrDefault);
            }
        };
        base.DpiChanged += delegate
        {
            overlay.position = null;
        };
    }

    public void Render(Preferences settings, PixelRect bounds, Activity activity, int frame, bool facingLeft, bool blanket = false)
    {
        BitmapSource bitmapSource = Sprites.Get(settings.Species, activity, frame, settings.Coat, settings.PetStyle);
        (ImageSource, Accessory, bool)? tuple = costume;
        BitmapSource bitmapSource2 = bitmapSource;
        Accessory accessory = settings.Life.Accessory;
        bool flag = blanket;
        bool hasValue = tuple.HasValue;
        if (!hasValue)
        {
            goto IL_007a;
        }
        if (hasValue)
        {
            (ImageSource, Accessory, bool) valueOrDefault = tuple.GetValueOrDefault();
            if (valueOrDefault.Item1 != bitmapSource2 || valueOrDefault.Item2 != accessory || valueOrDefault.Item3 != flag)
            {
                goto IL_007a;
            }
        }
        goto IL_01f9;
        IL_007a:
        costume = (bitmapSource, settings.Life.Accessory, blanket);
        if (settings.Life.Accessory == Accessory.None && !blanket)
        {
            sprite.Source = bitmapSource;
        }
        else
        {
            DrawingGroup drawingGroup = new DrawingGroup();
            drawingGroup.Children.Add(new ImageDrawing(bitmapSource, new Rect(0.0, 0.0, 48.0, 48.0)));
            SolidColorBrush brush = ((settings.Life.Accessory == Accessory.Bandana) ? Brushes.MediumAquamarine : Brushes.Orchid);
            Geometry geometry = ((settings.Life.Accessory == Accessory.Bandana) ? Geometry.Parse("M24,34 L32,35 26,41 Z") : new RectangleGeometry(new Rect(23.0, 33.0, 7.0, 2.0)));
            if (settings.Life.Accessory != Accessory.None)
            {
                drawingGroup.Children.Add(new GeometryDrawing(brush, null, geometry));
            }
            if (blanket)
            {
                drawingGroup.Children.Add(new GeometryDrawing(Brushes.MediumPurple, null, new RectangleGeometry(new Rect(6.0, 32.0, 28.0, 12.0), 4.0, 4.0)));
            }
            drawingGroup.Freeze();
            sprite.Source = new DrawingImage(drawingGroup);
        }
        goto IL_01f9;
        IL_01f9:
        if (!(sprite.RenderTransform is ScaleTransform scaleTransform) || scaleTransform.ScaleX < 0.0 != facingLeft)
        {
            sprite.RenderTransformOrigin = new Point(0.5, 0.5);
            sprite.RenderTransform = new ScaleTransform((!facingLeft) ? 1 : (-1), 1.0);
        }
        ShowAt(bounds, settings.ClickThrough, settings.AlwaysOnTop);
    }

    public void RenderFurniture(PixelRect bounds, HabitatItem item, bool alwaysOnTop, RoomColor color = RoomColor.Original,
        PetStyle style = PetStyle.ClassicPixel)
    {
        var appearance = (item, color, style);
        if (drawnItem != appearance && style != PetStyle.ClassicPixel)
        {
            sprite.Source = Sprites.GetFurniture(style, item, color);
            drawnItem = appearance;
        }
        else if (drawnItem != appearance)
        {
            DrawingGroup drawingGroup = new DrawingGroup();
            bool flag = item == HabitatItem.Cushion;
            Color color2 = (flag ? Color.FromRgb(129, 83, 153) : Color.FromRgb(131, 79, 46));
            if (color != RoomColor.Original)
            {
                color2 = ColorFor(color);
            }
            Color color3 = (flag ? Color.FromRgb(201, 150, 218) : Color.FromRgb(206, 154, 97));
            drawingGroup.Children.Add(new GeometryDrawing(new SolidColorBrush(color2), null, new RectangleGeometry(new Rect(0.0, 0.0, 56.0, 28.0), flag ? 14 : 6, flag ? 14 : 6)));
            drawingGroup.Children.Add(new GeometryDrawing(new SolidColorBrush(color3), null, new RectangleGeometry(new Rect(5.0, 5.0, 46.0, 7.0), 3.0, 3.0)));
            Geometry geometry;
            switch (item)
            {
            case HabitatItem.ScratchingPost:
                geometry = Geometry.Parse("M16,24 L16,2 28,2 28,20 43,20 43,24 Z");
                break;
            case HabitatItem.WindowPerch:
                geometry = Geometry.Parse("M14,2 L43,2 43,24 14,24 Z M18,6 L39,6 39,20 18,20 Z");
                break;
            case HabitatItem.DogBed:
                geometry = new RectangleGeometry(new Rect(9.0, 8.0, 38.0, 13.0), 6.0, 6.0);
                break;
            case HabitatItem.Ramp:
                geometry = Geometry.Parse("M4,24 L51,4 51,24 Z");
                break;
            case HabitatItem.Shelf:
                geometry = Geometry.Parse("M4,9 L52,9 52,14 46,14 46,26 42,26 42,14 14,14 14,26 10,26 10,14 4,14 Z");
                break;
            case HabitatItem.Hideout:
            case HabitatItem.Tunnel:
                geometry = Geometry.Parse("M8,25 L8,15 Q28,-10 48,15 L48,25 38,25 38,17 Q28,4 18,17 L18,25 Z");
                break;
            case HabitatItem.Blanket:
                geometry = Geometry.Parse("M4,7 L52,7 45,22 4,25 Z");
                break;
            case HabitatItem.Door:
                geometry = Geometry.Parse("M14,25 L14,2 42,2 42,25 36,25 36,7 20,7 20,25 Z");
                break;
            case HabitatItem.FoodBowl:
            case HabitatItem.WaterBowl:
                geometry = new EllipseGeometry(new Point(28.0, 12.0), 21.0, 8.0);
                break;
            case HabitatItem.CardboardBox:
                geometry = Geometry.Parse("M7,8 L47,8 44,26 11,26 Z M8,8 L15,1 44,1 48,8");
                break;
            case HabitatItem.Plant:
                geometry = Geometry.Parse("M22,23 L33,23 35,27 20,27 Z M28,3 Q40,4 29,14 Q15,15 16,5 Q24,5 28,10 Z M28,8 L28,25");
                break;
            case HabitatItem.ToyBasket:
                geometry = new EllipseGeometry(new Point(34.0, 10.0), 8.0, 8.0);
                break;
            default:
                geometry = Geometry.Empty;
                break;
            }
            Geometry geometry2 = geometry;
            DrawingCollection children = drawingGroup.Children;
            children.Add(new GeometryDrawing(item switch
            {
                HabitatItem.WaterBowl => Brushes.LightSkyBlue,
                HabitatItem.FoodBowl => Brushes.SandyBrown,
                HabitatItem.CardboardBox => Brushes.BurlyWood,
                _ => Brushes.MediumAquamarine,
            }, null, geometry2));
            drawingGroup.Freeze();
            sprite.Source = new DrawingImage(drawingGroup);
            drawnItem = appearance;
        }
        ShowAt(bounds, passThrough: true, alwaysOnTop);
    }

    public void Say(string text)
    {
        if (base.IsVisible)
        {
            Popup bubble = new Popup
            {
                Child = new Border
                {
                    Padding = new Thickness(10.0, 5.0, 10.0, 5.0),
                    Background = Brushes.Lavender,
                    CornerRadius = new CornerRadius(8.0),
                    Child = new TextBlock
                    {
                        Text = text,
                        Foreground = Brushes.Black
                    }
                },
                PlacementTarget = sprite,
                Placement = PlacementMode.Top,
                AllowsTransparency = true,
                IsHitTestVisible = false,
                IsOpen = true
            };
            DispatcherTimer timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(3L)
            };
            timer.Tick += delegate
            {
                timer.Stop();
                bubble.IsOpen = false;
            };
            timer.Start();
        }
    }

    internal static Color ColorFor(RoomColor color)
    {
        return color switch
        {
            RoomColor.Lavender => Colors.MediumPurple,
            RoomColor.Amber => Colors.SandyBrown,
            RoomColor.Mint => Colors.MediumAquamarine,
            _ => Colors.SlateGray,
        };
    }

    public void RenderToy(PixelRect bounds, Species species, bool alwaysOnTop, ToyDesign? design = null)
    {
        if (design is null)
        {
            design = ((species == Species.Dog) ? new ToyDesign() : new ToyDesign(ToyShape.Feather, ToyMotion.Flutter));
        }
        (Species, ToyDesign)? tuple = toyAppearance;
        ToyDesign toyDesign = design;
        bool hasValue = tuple.HasValue;
        if (!hasValue)
        {
            goto IL_0064;
        }
        if (hasValue)
        {
            (Species, ToyDesign) valueOrDefault = tuple.GetValueOrDefault();
            if (valueOrDefault.Item1 != species || valueOrDefault.Item2 != toyDesign)
            {
                goto IL_0064;
            }
        }
        goto IL_0120;
        IL_0120:
        ShowAt(bounds, passThrough: true, alwaysOnTop);
        return;
        IL_0064:
        toyAppearance = (species, design);
        Geometry geometry = design.Shape switch
        {
            ToyShape.Feather => Geometry.Parse("M1,15 L7,3 15,0 13,7 1,15 Z"),
            ToyShape.Yarn => Geometry.Parse("M2,8 Q2,1 9,1 Q16,2 14,11 Q12,17 5,14 Q1,13 2,8 Z M13,11 L16,15"),
            _ => new EllipseGeometry(new Point(8.0, 8.0), 7.0, 7.0),
        };
        DrawingImage drawingImage = new DrawingImage(new GeometryDrawing(new SolidColorBrush(ColorFor(design.Color)), new Pen(Brushes.DarkSlateGray, 0.8), geometry));
        drawingImage.Freeze();
        sprite.Source = drawingImage;
        goto IL_0120;
    }

    private void ShowAt(PixelRect bounds, bool passThrough, bool alwaysOnTop)
    {
        bool flag = clickThrough != passThrough;
        bool flag2 = topmost != alwaysOnTop;
        clickThrough = passThrough;
        topmost = alwaysOnTop;
        bool flag3 = position != bounds;
        position = bounds;
        if (!base.IsVisible)
        {
            Show();
            DesktopWindows.SetOverlayStyle(this, clickThrough);
            DesktopWindows.SetTopmost(this, topmost);
            DesktopWindows.Place(this, bounds);
            return;
        }
        if (flag)
        {
            DesktopWindows.SetOverlayStyle(this, clickThrough);
        }
        if (flag2)
        {
            DesktopWindows.SetTopmost(this, topmost);
        }
        if (flag3)
        {
            DesktopWindows.Place(this, bounds);
        }
    }
}
