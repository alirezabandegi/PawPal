// SPDX-License-Identifier: Apache-2.0
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using PawPal.Core;

namespace PawPal;

internal sealed class RoomEditor : Window
{
    private readonly List<RoomItem> items;

    private readonly Canvas scene = new Canvas
    {
        Height = 270.0,
        ClipToBounds = true,
        Background = Brushes.DarkSlateBlue
    };

    private readonly ComboBox picker = new ComboBox
    {
        ItemsSource = Enum.GetValues<HabitatItem>().Skip(1),
        SelectedIndex = 0
    };

    private readonly ComboBox color = new ComboBox
    {
        ItemsSource = Enum.GetValues<RoomColor>(),
        SelectedIndex = 0
    };

    private readonly Slider horizontal = new Slider
    {
        Minimum = 0.0,
        Maximum = 100.0,
        TickFrequency = 1.0,
        IsSnapToTickEnabled = true,
        Width = 112.0
    };

    private readonly Slider depth = new Slider
    {
        Minimum = 0.0,
        Maximum = 100.0,
        TickFrequency = 1.0,
        IsSnapToTickEnabled = true,
        Width = 112.0
    };

    private readonly TextBlock status = new TextBlock
    {
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0.0, 9.0, 0.0, 0.0)
    };

    private int selected = -1;

    private bool syncing;

    public RoomItem[] Items => items.ToArray();

    public RoomEditor(RoomItem[] source)
    {
        items = source.ToList();
        base.Title = "Interactive habitat";
        base.Width = 690.0;
        base.Height = 510.0;
        base.MinWidth = 475.0;
        base.MinHeight = 450.0;
        base.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        base.Style = (Style)FindResource(typeof(Window));
        StackPanel stackPanel = (StackPanel)(base.Content = new StackPanel
        {
            Margin = new Thickness(20.0)
        });
        stackPanel.Children.Add(new TextBlock
        {
            Text = "Arrange up to eight objects. Drag any object, or select it and use the position controls.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
        });
        stackPanel.Children.Add(scene);
        scene.SizeChanged += delegate
        {
            RenderRoom();
        };
        WrapPanel wrapPanel = new WrapPanel
        {
            Margin = new Thickness(0.0, 8.0, 0.0, 0.0)
        };
        stackPanel.Children.Add(wrapPanel);
        wrapPanel.Children.Add(picker);
        AutomationProperties.SetAutomationId(Button(wrapPanel, "Add", Add), "AddFurniture");
        Button(wrapPanel, "Remove", delegate
        {
            if (selected >= 0)
            {
                items.RemoveAt(selected);
                Select(-1);
            }
        });
        wrapPanel.Children.Add(color);
        color.SelectionChanged += delegate
        {
            Change();
        };
        WrapPanel wrapPanel2 = new WrapPanel();
        stackPanel.Children.Add(wrapPanel2);
        wrapPanel2.Children.Add(new Label
        {
            Content = "Left",
            Target = horizontal
        });
        wrapPanel2.Children.Add(horizontal);
        wrapPanel2.Children.Add(new Label
        {
            Content = "Depth",
            Target = depth
        });
        wrapPanel2.Children.Add(depth);
        horizontal.ValueChanged += delegate
        {
            Change();
        };
        depth.ValueChanged += delegate
        {
            Change();
        };
        WrapPanel wrapPanel3 = new WrapPanel();
        stackPanel.Children.Add(wrapPanel3);
        AutomationProperties.SetAutomationId(Button(wrapPanel3, "Save layout", delegate
        {
            if (items.Select((RoomItem item) => (Position: item.Position, Depth: item.Depth)).Distinct().Count() != items.Count)
            {
                status.Text = "Separate the objects that share the same position.";
            }
            else
            {
                base.DialogResult = true;
            }
        }), "SaveFurniture");
        Button(wrapPanel3, "Cancel", delegate
        {
            base.DialogResult = false;
        });
        stackPanel.Children.Add(status);
        Select((items.Count == 0) ? (-1) : 0);
    }

    private void Add()
    {
        if (items.Count >= 8)
        {
            status.Text = "This habitat can hold up to eight objects.";
        }
        else
        {
            if (!(picker.SelectedItem is HabitatItem item))
            {
                return;
            }
            int position = Enumerable.Range(0, 101).First((int value) => items.All((RoomItem other) => other.Position != value || other.Depth != 75));
            items.Add(new RoomItem(item, position, RoomColor.Original, 75));
            Select(items.Count - 1);
        }
    }

    private void Select(int index, bool repaint = true)
    {
        selected = index;
        syncing = true;
        bool flag = index >= 0;
        Slider slider = horizontal;
        Slider slider2 = depth;
        bool flag2 = (color.IsEnabled = flag);
        bool isEnabled = (slider2.IsEnabled = flag2);
        slider.IsEnabled = isEnabled;
        if (flag)
        {
            RoomItem roomItem = items[index];
            horizontal.Value = roomItem.Position;
            depth.Value = roomItem.Depth;
            color.SelectedItem = roomItem.Color;
            status.Text = $"Selected {roomItem.Item}";
        }
        syncing = false;
        if (repaint)
        {
            RenderRoom();
        }
    }

    private void Change()
    {
        if (!syncing && selected >= 0 && color.SelectedItem is RoomColor roomColor)
        {
            items[selected] = items[selected]with
            {
                Position = (int)horizontal.Value,
                Depth = (int)depth.Value,
                Color = roomColor
            };
            RenderRoom();
        }
    }

    private void RenderRoom()
    {
        scene.Children.Clear();
        for (int i = 0; i < items.Count; i++)
        {
            int index = i;
            RoomItem roomItem = items[i];
            Thumb token = new Thumb
            {
                Width = 90.0,
                Height = 32.0,
                Cursor = Cursors.SizeAll,
                ToolTip = roomItem.Item.ToString(),
                Background = new SolidColorBrush(Overlay.ColorFor(roomItem.Color))
            };
            AutomationProperties.SetName(token, roomItem.Item.ToString());
            ControlTemplate controlTemplate = new ControlTemplate(typeof(Thumb));
            FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(Border));
            frameworkElementFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            frameworkElementFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(8.0));
            FrameworkElementFactory frameworkElementFactory2 = new FrameworkElementFactory(typeof(TextBlock));
            frameworkElementFactory2.SetValue(TextBlock.TextProperty, roomItem.Item.ToString());
            frameworkElementFactory2.SetValue(TextBlock.ForegroundProperty, Brushes.White);
            frameworkElementFactory2.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            frameworkElementFactory2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            frameworkElementFactory.AppendChild(frameworkElementFactory2);
            controlTemplate.VisualTree = frameworkElementFactory;
            token.Template = controlTemplate;
            double spanX = Math.Max(1.0, scene.ActualWidth - token.Width);
            double spanY = Math.Max(1.0, scene.Height - token.Height);
            Canvas.SetLeft(token, spanX * (double)roomItem.Position / 100.0);
            Canvas.SetTop(token, spanY * (double)roomItem.Depth / 100.0);
            token.DragStarted += delegate
            {
                Select(index, repaint: false);
            };
            token.DragDelta += delegate(object _, DragDeltaEventArgs movement)
            {
                double num = Math.Clamp(Canvas.GetLeft(token) + movement.HorizontalChange, 0.0, spanX);
                double num2 = Math.Clamp(Canvas.GetTop(token) + movement.VerticalChange, 0.0, spanY);
                Canvas.SetLeft(token, num);
                Canvas.SetTop(token, num2);
                items[index] = items[index]with
                {
                    Position = (int)Math.Round(num * 100.0 / spanX),
                    Depth = (int)Math.Round(num2 * 100.0 / spanY)
                };
                Select(index, repaint: false);
            };
            token.GotKeyboardFocus += delegate
            {
                Select(index, repaint: false);
            };
            token.DragCompleted += delegate
            {
                Select(index);
            };
            scene.Children.Add(token);
        }
    }

    private static Button Button(Panel parent, string title, Action run)
    {
        Button button = new Button
        {
            Content = title,
            Margin = new Thickness(4.0),
            Padding = new Thickness(8.0, 4.0, 8.0, 4.0)
        };
        button.Click += delegate
        {
            run();
        };
        parent.Children.Add(button);
        return button;
    }
}
