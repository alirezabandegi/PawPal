// SPDX-License-Identifier: Apache-2.0
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Media.Imaging;
using PawPal.Core;
using PawPal.Windows;

namespace PawPal;

internal sealed class MainViewModel : INotifyPropertyChanged
{
    private Preferences preferences = new();
    public event PropertyChangedEventHandler? PropertyChanged;
    public string Status { get; private set; } = "Choose your first desktop companion.";
    public BitmapImage? Preview { get; private set; }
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

    public void ShowStatus(string message)
    {
        Status = message;
        PropertyChanged?.Invoke(this, new(nameof(Status)));
    }

    public void ShowPreview(BitmapImage preview)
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
