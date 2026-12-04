// SPDX-License-Identifier: Apache-2.0
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Media.Imaging;
using PawPal.Core;
using PawPal.Engine;
using PawPal.Windows;

namespace PawPal;

internal sealed class MainViewModel : INotifyPropertyChanged
{
    private Preferences preferences = new();
    public event PropertyChangedEventHandler? PropertyChanged;
    public string FocusLabel { get; private set; } = "";
    public string FocusAction { get; private set; } = "Start 25-minute _focus";
    public string CompanionHint => HasCompanion
        ? "Customize your companion and save your changes."
        : "Choose a cat or dog, give them a name, and welcome them home.";
    public bool HasCompanion => preferences.Name.Length != 0;
    public string MoodLabel { get; private set; } = "";
    public string CareMeters { get; private set; } = "";
    public string BondLabel { get; private set; } = "";
    public string Journal { get; private set; } = "";
    public string Dialogue { get; private set; } = "";
    public string Status { get; private set; } = "Choose your first desktop companion.";
    public BitmapSource? Preview { get; private set; }
    public IReadOnlyList<DesktopMonitor> Monitors { get; private set; } = [];
    public string CompanionHeading => preferences.Name.Length == 0 ? "Meet your companion" : preferences.Name;
    public string CompanionAction => preferences.Name.Length == 0 ? "_Welcome home" : "_Save companion";
    public string VisibilityLabel => preferences.Name.Length == 0 ? "Ready to adopt"
        : preferences.Hidden ? "Companion hidden" : "Companion on desktop";
    public string VisibilityAction => preferences.Hidden ? "_Show companion" : "_Hide companion";
    public string HabitatLabel => preferences.Region is { } area
        ? $"Saved habitat · {area.Width} × {area.Height} px" : "Habitat follows the default corner until saved.";

    public void ShowPreferences(Preferences updated)
    {
        preferences = updated;
        PropertyChanged?.Invoke(this, new(null));
    }

    public void ShowFocus(FocusTimer timer)
    {
        string label = timer.IsRunning
            ? $"Quiet company · {System.TimeSpan.FromSeconds(System.Math.Ceiling(timer.Remaining.TotalSeconds)):mm\\:ss}"
            : "";
        string action = timer.IsRunning ? "End _focus" : "Start 25-minute _focus";
        if (label == FocusLabel && action == FocusAction)
            return;
        FocusLabel = label;
        FocusAction = action;
        PropertyChanged?.Invoke(this, new(nameof(FocusLabel)));
        PropertyChanged?.Invoke(this, new(nameof(FocusAction)));
    }

    public void ShowCare(CareState state, string? reply = null)
    {
        MoodLabel = CompanionText.MoodLabel(Care.GetMood(state));
        CareMeters = $"{CompanionText.Meters(state)} · Water {state.Hydration:0}%";
        PropertyChanged?.Invoke(this, new(nameof(MoodLabel)));
        PropertyChanged?.Invoke(this, new(nameof(CareMeters)));
        string updatedBond = $"Bond · {state.Bond}";
        if (updatedBond != BondLabel)
        {
            BondLabel = updatedBond;
            PropertyChanged?.Invoke(this, new(nameof(BondLabel)));
        }
        string updatedJournal = string.Join("\n", state.Journal.Take(5)
            .Select(entry => $"{entry.When.ToLocalTime():g} · {entry.Moment}"));
        if (updatedJournal != Journal)
        {
            Journal = updatedJournal;
            PropertyChanged?.Invoke(this, new(nameof(Journal)));
        }
        if (reply is not null)
        {
            Dialogue = reply;
            PropertyChanged?.Invoke(this, new(nameof(Dialogue)));
        }
    }

    public void ShowStatus(string message)
    {
        Status = message;
        PropertyChanged?.Invoke(this, new(nameof(Status)));
    }

    public void ShowPreview(BitmapSource preview)
    {
        if (ReferenceEquals(Preview, preview))
            return;
        Preview = preview;
        PropertyChanged?.Invoke(this, new(nameof(Preview)));
    }

    public void ShowMonitors(IReadOnlyList<DesktopMonitor> monitors)
    {
        Monitors = monitors;
        PropertyChanged?.Invoke(this, new(nameof(Monitors)));
    }
}
