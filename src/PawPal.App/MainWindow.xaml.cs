// SPDX-License-Identifier: Apache-2.0
using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using PawPal.Core;
using PawPal.Engine;
using PawPal.Windows;

namespace PawPal;

internal partial class MainWindow : Window
{
    private readonly CompanionSession session;
    private readonly MainViewModel model;
    private bool syncing = true;
    private readonly SpriteAnimation animation = new();
    private Species DraftSpecies => DogChoice.IsChecked == true ? Species.Dog : Species.Cat;

    public MainWindow(CompanionSession session, MainViewModel model)
    {
        this.session = session;
        this.model = model;
        InitializeComponent();
        DataContext = model;
        UpdatePreferences(resetForm: true);
        model.ShowPreview(Sprites.Get(DraftSpecies));
        Icon = session.Icon.ToBitmapSource();
    }

    public void UpdatePreferences(bool resetForm = false)
    {
        syncing = true;
        var settings = session.Settings;
        model.ShowPreferences(settings);
        if (resetForm)
        {
            CompanionName.Text = settings.Name;
            CatChoice.IsChecked = settings.Species == Species.Cat;
            DogChoice.IsChecked = settings.Species == Species.Dog;
        }
        SizeChoice.SelectedIndex = settings.SpriteScale - 1;
        MotionChoice.IsChecked = settings.ReducedMotion;
        TopChoice.IsChecked = settings.AlwaysOnTop;
        ThroughChoice.IsChecked = settings.ClickThrough;
        syncing = false;
    }

    public void UpdateMonitors()
    {
        var selected = (MonitorChoice.SelectedItem as DesktopMonitor)?.Device ?? session.Settings.Monitor;
        syncing = true;
        model.ShowMonitors(session.Monitors);
        MonitorChoice.SelectedItem = session.Monitors.FirstOrDefault(monitor => monitor.Device == selected)
            ?? session.Monitors.FirstOrDefault();
        syncing = false;
    }

    public void PreviewTick(TimeSpan elapsed)
    {
        if (IsVisible && WindowState != WindowState.Minimized)
        {
            int frame = animation.Advance(Activity.Idle, elapsed,
                session.Settings.ReducedMotion || !SystemParameters.ClientAreaAnimation);
            model.ShowPreview(Sprites.Get(DraftSpecies, Activity.Idle, frame));
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!session.Exiting)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnClosing(e);
    }

    private void PreviewSpecies(object sender, RoutedEventArgs e)
    {
        if (!syncing)
            model.ShowPreview(Sprites.Get(DraftSpecies));
    }

    private void ApplyCompanion(object sender, RoutedEventArgs e)
    {
        string name = CompanionName.Text.Trim();
        if (name.Length == 0)
            name = DraftSpecies == Species.Dog ? "Biscuit" : "Marmalade";
        if (name.Any(char.IsControl))
        {
            model.ShowStatus("Use a name without line breaks or control characters.");
            return;
        }

        session.Apply(session.Settings with { Name = name, Species = DraftSpecies, Hidden = false },
            $"{name} is home. You can draw a habitat or choose a corner preset.", resetCompanion: true);
    }

    private void SettingsChanged(object sender, RoutedEventArgs e)
    {
        if (syncing)
            return;
        session.Apply(session.Settings with
        {
            SpriteScale = SizeChoice.SelectedIndex + 1,
            ReducedMotion = MotionChoice.IsChecked == true,
            AlwaysOnTop = TopChoice.IsChecked == true,
            ClickThrough = ThroughChoice.IsChecked == true
        }, "Desktop settings saved.");
    }

    private void MonitorChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!syncing && MonitorChoice.SelectedItem is DesktopMonitor monitor &&
            monitor.Device != session.Settings.Monitor)
            model.ShowStatus("Apply a corner preset or draw a habitat to use this display.");
    }

    private void ApplyPreset(object sender, RoutedEventArgs e)
    {
        if (MonitorChoice.SelectedItem is DesktopMonitor monitor &&
            CornerChoice.SelectedItem is ComboBoxItem { Tag: string value })
            session.SetPreset(monitor, Enum.Parse<HabitatCorner>(value));
        else
            model.ShowStatus("No suitable display is available.");
    }

    private void EditHabitat(object sender, RoutedEventArgs e) =>
        session.EditHabitat(MonitorChoice.SelectedItem as DesktopMonitor);

    private void ToggleCompanion(object sender, RoutedEventArgs e) => session.ToggleVisibility();
}
