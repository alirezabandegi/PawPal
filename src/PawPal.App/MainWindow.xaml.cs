// SPDX-License-Identifier: Apache-2.0
using System;
using System.ComponentModel;
using System.Linq;
using System.IO;
using System.Text.Json;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using PawPal.Core;
using PawPal.Engine;
using PawPal.Infrastructure;
using PawPal.Windows;

namespace PawPal;

internal partial class MainWindow : Window
{
    private readonly CompanionSession session;
    private readonly MainViewModel model;
    private bool syncing = true;
    private HabitatItem? studioFurniture;
    private Species? draftSpecies;
    private readonly SpriteAnimation animation = new();
    private Species DraftSpecies => DogChoice.IsChecked == true ? Species.Dog : Species.Cat;

    private Coat DraftCoat => (Coat)Math.Max(0, CoatChoice.SelectedIndex);

    public MainWindow(CompanionSession session, MainViewModel model)
    {
        this.session = session;
        this.model = model;
        InitializeComponent();
        DataContext = model;
        UpdatePreferences(resetForm: true);
        model.ShowPreview(Sprites.Get(DraftSpecies, coat: DraftCoat));
        Icon = session.Icon.ToBitmapSource();
    }

    public void UpdatePreferences(bool resetForm = false)
    {
        syncing = true;
        var settings = session.Settings;
        model.ShowPreferences(settings);
        if (resetForm)
        {
            draftSpecies = settings.Species;
            CompanionName.Text = settings.Name;
            CatChoice.IsChecked = settings.Species == Species.Cat;
            DogChoice.IsChecked = settings.Species == Species.Dog;
            TemperamentChoice.SelectedIndex = (int)settings.Care.Temperament;
            CoatChoice.SelectedIndex = (int)settings.Coat;
            FavoriteChoice.SelectedIndex = (int)settings.Care.Favorite;
            StudioGreeting.Text = settings.Greeting;
            studioFurniture = null;
        }
        FurnitureChoice.SelectedIndex = (int)(studioFurniture ?? settings.Furniture);
        SizeChoice.SelectedIndex = settings.SpriteScale - 1;
        ThemeChoice.SelectedIndex = (int)settings.Theme;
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
                session.Settings.ReducedMotion);
            model.ShowPreview(Sprites.Get(DraftSpecies, Activity.Idle, frame, DraftCoat));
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
        if (syncing)
            return;
        if (draftSpecies != DraftSpecies)
        {
            var selection = DraftSpecies;
            draftSpecies = selection;
            var saved = selection == session.Settings.Species ? PetProfile.From(session.Settings) : session.Settings.OtherPet;
            syncing = true;
            CompanionName.Text = saved?.Name ?? "";
            CoatChoice.SelectedIndex = (int)(saved?.Coat ?? Coat.Original);
            TemperamentChoice.SelectedIndex = (int)(saved?.Care.Temperament ?? Temperament.Curious);
            FavoriteChoice.SelectedIndex = (int)(saved?.Care.Favorite ?? CareMoment.Played);
            StudioGreeting.Text = saved?.Greeting ?? "";
            syncing = false;
        }
        model.ShowPreview(Sprites.Get(DraftSpecies, coat: DraftCoat));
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

        var updated = session.ForAdoption(DraftSpecies, name, DateTimeOffset.UtcNow);
        var care = updated.Care;
        care = care with { Temperament = (Temperament)TemperamentChoice.SelectedIndex, Favorite = (CareMoment)FavoriteChoice.SelectedIndex };
        if (!StudioPack.IsGreeting(StudioGreeting.Text))
        {
            model.ShowStatus("Use a greeting without line breaks or control characters.");
            return;
        }
        session.Apply(updated with
        {
            Hidden = false,
            Care = care, Coat = DraftCoat, Greeting = StudioGreeting.Text,
            Furniture = studioFurniture ?? session.Settings.Furniture
        },
            $"{name} is home. You can draw a habitat or choose a corner preset.", resetCompanion: true);
    }

    private const string PackFilter = "PawPal preferences pack (*.json)|*.json";

    private void ImportPack(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = PackFilter, CheckFileExists = true };
        if (dialog.ShowDialog(this) != true)
            return;
        try
        {
            var pack = StudioPacks.Load(dialog.FileName);
            studioFurniture = pack.Furniture;
            syncing = true;
            FurnitureChoice.SelectedIndex = (int)pack.Furniture;
            syncing = false;
            CoatChoice.SelectedIndex = (int)pack.Coat;
            TemperamentChoice.SelectedIndex = (int)pack.Personality;
            StudioGreeting.Text = pack.Greeting;
            model.ShowStatus("Pack loaded. Save your companion to apply the imported settings.");
        }
        catch (Exception error) when (error is JsonException or InvalidDataException or IOException or UnauthorizedAccessException)
        {
            model.ShowStatus("PawPal could not read this pack. Choose a valid PawPal JSON pack under 8 KiB.");
        }
    }

    private void ExportPack(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Filter = PackFilter, FileName = "pawpal-studio.json" };
        if (dialog.ShowDialog(this) != true)
            return;
        try
        {
            StudioPacks.Save(dialog.FileName, new StudioPack
            {
                Format = 1, Coat = DraftCoat, Furniture = studioFurniture ?? session.Settings.Furniture,
                Personality = (Temperament)TemperamentChoice.SelectedIndex, Greeting = StudioGreeting.Text
            });
            model.ShowStatus("Studio pack exported.");
        }
        catch (Exception error) when (error is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            model.ShowStatus("PawPal could not save the Studio pack. Check the file path and greeting.");
        }
    }

    private void CareSelected(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string action } && Enum.TryParse<CareAction>(action, out var selected))
            session.CareFor(selected);
    }

    private void SettingsChanged(object sender, RoutedEventArgs e)
    {
        if (syncing)
            return;
        if (ReferenceEquals(sender, FurnitureChoice))
            studioFurniture = null;
        session.Apply(session.Settings with
        {
            SpriteScale = SizeChoice.SelectedIndex + 1,
            Theme = (Theme)ThemeChoice.SelectedIndex,
            Furniture = ReferenceEquals(sender, FurnitureChoice) ? (HabitatItem)FurnitureChoice.SelectedIndex : session.Settings.Furniture,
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

    private void ToggleFocus(object sender, RoutedEventArgs e) => session.ToggleFocus();

    private void OpenPlayroom(object sender, RoutedEventArgs e) => session.OpenPlayroom();

    private void OpenCompanionSettings(object sender, RoutedEventArgs e) => session.OpenLifeSettings();

    private void ToggleCompanion(object sender, RoutedEventArgs e) => session.ToggleVisibility();
}
