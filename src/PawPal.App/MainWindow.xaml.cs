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
    private (string Monitor, PixelRect? Region)? previousHabitat;
    private DateTimeOffset reactionUntil;
    private Activity previewActivity;
    private bool guideRequested;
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
        model.ShowPreview(Sprites.Get(DraftSpecies, coat: DraftCoat, style: session.Settings.PetStyle));
        Icon = session.Icon.ToBitmapSource();
        CompanionProfile.IsExpanded = !model.HasCompanion;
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
        ArtStyleChoice.SelectedIndex = (int)settings.PetStyle;
        SizeChoice.SelectedIndex = settings.SpriteScale - 1;
        ThemeChoice.SelectedIndex = (int)settings.Theme;
        MotionChoice.IsChecked = settings.ReducedMotion;
        TopChoice.IsChecked = settings.AlwaysOnTop;
        ThroughChoice.IsChecked = settings.ClickThrough;
        syncing = false;
        RefreshGuide();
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
            var pose = DateTimeOffset.UtcNow < reactionUntil ? previewActivity : Activity.Idle;
            int frame = animation.Advance(pose, elapsed, session.Settings.ReducedMotion);
            model.ShowPreview(Sprites.Get(DraftSpecies, pose, frame, DraftCoat, session.Settings.PetStyle));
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
        model.ShowPreview(Sprites.Get(DraftSpecies, coat: DraftCoat, style: session.Settings.PetStyle));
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
        var adopting = !model.HasCompanion;
        session.Apply(updated with
        {
            Hidden = false,
            Care = care, Coat = DraftCoat, Greeting = StudioGreeting.Text,
            Furniture = studioFurniture ?? session.Settings.Furniture
        },
            $"{name} is home. You can draw a habitat or choose a corner preset.", resetCompanion: true);
        if (adopting && model.HasCompanion)
            CompanionProfile.IsExpanded = false;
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

    private void ChangeArtStyle(object sender, SelectionChangedEventArgs e)
    {
        if (syncing || ArtStyleChoice.SelectedItem is not ComboBoxItem item)
            return;
        session.Apply(session.Settings with { PetStyle = (PetStyle)ArtStyleChoice.SelectedIndex },
            $"{item.Content} applied to your pet and habitat.");
    }

    private void PreviewPose(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string action } && Enum.TryParse<Activity>(action, out var pose))
        {
            previewActivity = pose;
            reactionUntil = DateTimeOffset.UtcNow.AddSeconds(3);
        }
    }

    private void CareSelected(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string action })
            return;
        if (action == "Room")
        {
            DashboardTabs.SelectedItem = HabitatTab;
            session.OpenRoomEditor(this);
            return;
        }
        if (!Enum.TryParse<CareAction>(action, out var selected))
            return;

        var journal = session.Settings.Care.Journal;
        session.CareFor(selected);
        if (journal == session.Settings.Care.Journal)
            return;
        previewActivity = selected switch
        {
            CareAction.Feed => Activity.Eat,
            CareAction.Play => Activity.Trick,
            CareAction.Nap => Activity.Sleep,
            _ => Activity.Greet
        };
        reactionUntil = DateTimeOffset.UtcNow.AddSeconds(2);
        RefreshGuide();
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
        }, ReferenceEquals(sender, ThroughChoice)
            ? ThroughChoice.IsChecked == true
                ? "Click-through is on. Turn it off here or from the PawPal tray menu."
                : "Click-through is off. You can click your pet again."
            : ReferenceEquals(sender, MotionChoice)
                ? MotionChoice.IsChecked == true ? "Reduced motion is on." : "Reduced motion is off."
                : ReferenceEquals(sender, FurnitureChoice) ? "Habitat furniture updated." : "Desktop settings saved.");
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
            ChangeHabitat(() => session.SetPreset(monitor, Enum.Parse<HabitatCorner>(value)));
        else
            model.ShowStatus("No suitable display is available.");
    }

    private void EditHabitat(object sender, RoutedEventArgs e) =>
        ChangeHabitat(() => session.EditHabitat(MonitorChoice.SelectedItem as DesktopMonitor));

    private void ChangeHabitat(Action change)
    {
        var before = (session.Settings.Monitor, session.Settings.Region);
        change();
        if (before == (session.Settings.Monitor, session.Settings.Region))
            return;
        previousHabitat = before;
        UndoHabitatButton.IsEnabled = true;
    }

    private void UndoHabitat(object sender, RoutedEventArgs e)
    {
        if (previousHabitat is not { } before)
            return;
        var restored = session.Settings with { Monitor = before.Monitor, Region = before.Region };
        session.Apply(restored, "Previous habitat restored.");
        if (session.Settings != restored)
            return;
        previousHabitat = null;
        UndoHabitatButton.IsEnabled = false;
        MonitorChoice.SelectedItem = session.Monitors.FirstOrDefault(monitor => monitor.Device == before.Monitor)
            ?? session.Monitors.FirstOrDefault();
    }

    private void ArrangeFurniture(object sender, RoutedEventArgs e) => session.OpenRoomEditor(this);

    private void ThrowToy(object sender, RoutedEventArgs e) => session.StartToy(reportUnavailable: true);

    private void DashboardTabChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.Source == DashboardTabs && !syncing)
            RefreshGuide();
    }

    private void RefreshGuide()
    {
        var settings = session.Settings;
        bool unfinished = !model.HasCompanion || settings.Region is null || settings.Care.Bond == 0;
        Guide.Visibility = guideRequested || (!settings.HideGettingStartedTips && unfinished)
            ? Visibility.Visible : Visibility.Collapsed;
        (GuideText.Text, GuideAction.Content) = !model.HasCompanion
            ? ("Choose a cat or dog, give them a name, and welcome them home.", "Choose a pet")
            : settings.Region is null
                ? ("Give your pet a home. Choose a display and apply a corner preset, or draw your own area.", "Go to Habitat")
                : settings.Care.Bond == 0
                    ? ("Try feeding, playing, talking, or napping. Your pet will respond and the care meters will update.", "Go to My Pet")
                    : ("Try placing a bed in Habitat or starting a game in Playroom.", "Go to Playroom");
    }

    private void ToggleGuide(object sender, RoutedEventArgs e)
    {
        guideRequested = Guide.Visibility != Visibility.Visible;
        session.Apply(session.Settings with { HideGettingStartedTips = !guideRequested },
            guideRequested ? "Getting-started tips shown." : "Getting-started tips hidden.");
    }

    private void NextGuide(object sender, RoutedEventArgs e)
    {
        DashboardTabs.SelectedItem = !model.HasCompanion ? MyPetTab
            : session.Settings.Region is null ? HabitatTab
            : session.Settings.Care.Bond == 0 ? MyPetTab : PlayroomTab;
        if (!model.HasCompanion)
        {
            CompanionProfile.IsExpanded = true;
            CompanionName.Focus();
        }
    }

    private void ToggleFocus(object sender, RoutedEventArgs e) => session.ToggleFocus();

    private void OpenPlayroom(object sender, RoutedEventArgs e) => session.OpenPlayroom();

    private void OpenWindowsSettings(object sender, RoutedEventArgs e) => session.OpenPlayroom(desktopSettings: true);

    private void OpenCompanionSettings(object sender, RoutedEventArgs e) => session.OpenLifeSettings();

    private void ToggleCompanion(object sender, RoutedEventArgs e) => session.ToggleVisibility();
}
