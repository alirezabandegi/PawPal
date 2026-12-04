// SPDX-License-Identifier: Apache-2.0
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using Microsoft.Win32;
using PawPal.Core;
using PawPal.Engine;

namespace PawPal;

internal sealed class CompanionSettings : Window
{
    private readonly CompanionSession session;
    private readonly TabControl options = new();
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap, Margin = new(0, 10, 0, 0) };
    private const string BackupFilter = "PawPal backup (*.pawpal.json)|*.pawpal.json";

    public CompanionSettings(CompanionSession session)
    {
        this.session = session;
        Title = "Companions, routines and backups";
        Width = 660;
        Height = 620;
        MinWidth = 460;
        MinHeight = 380;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Style = (Style)FindResource(typeof(Window));
        var layout = new DockPanel { Margin = new(22) };
        DockPanel.SetDock(status, Dock.Bottom);
        layout.Children.Add(status);
        layout.Children.Add(options);
        Content = layout;
        Populate();
    }

    private void Populate()
    {
        int selected = Math.Max(0, options.SelectedIndex);
        options.Items.Clear();
        var profile = Page("Companions");
        var routines = Page("Routines");
        var rooms = Page("Habitats");
        var files = Page("Backups");
        Preferences preferences = session.Settings;

        profile.Children.Add(new TextBlock { Text = preferences.Name.Length == 0 ? "Adopt a companion in the dashboard."
            : $"Active companion · {preferences.Name} ({preferences.Species})", TextWrapping = TextWrapping.Wrap });
        if (preferences.OtherPet is { } other)
            AutomationProperties.SetAutomationId(Button(profile, $"Switch to {other.Name}", () => { session.SwitchCompanion(); Populate(); }), "SwitchProfile");
        else
            Hint(profile, "Adopt a cat and a dog from the dashboard to keep two separate companions.");
        AutomationProperties.SetAutomationId(Check(profile, "Let both pets share this habitat", preferences.SharedHabitat,
            v => Apply(s => s with { SharedHabitat = v })), "SharedHabitat");
        Hint(profile, "Drag your pet and release inside the habitat to toss a ball or move a feather. The tray also has a toy action.");
        Button(profile, "Play with a toy", () => { session.StartToy(); Populate(); });
        Label(profile, $"Accessories · {preferences.Life.ToyPlays} toy plays · {preferences.Life.FocusSessions} focus sessions");
        Hint(profile, "Unlock the bandana after three toy plays and the collar after three completed focus sessions.");
        var accessory = Select(profile, "Accessory", Enum.GetValues<Accessory>().Where(preferences.Life.IsUnlocked).ToArray(),
            preferences.Life.Accessory);
        accessory.SelectionChanged += (_, _) => { if (accessory.SelectedItem is Accessory value) Apply(s => s with { Life = s.Life with { Accessory = value } }); };
        Label(profile, "Scrapbook");
        foreach (var entry in preferences.Life.Memories)
            Hint(profile, $"{entry.When.ToLocalTime():d} · {entry.Title}{(entry.Note.Length == 0 ? "" : $" · {entry.Note}")}");
        var note = Field(profile, "New memory", "", 120);
        Button(profile, "Save memory", () =>
        {
            if (session.Settings.Name.Length == 0 || !TextRules.IsValid(note.Text.Trim(), 120) || note.Text.Trim().Length == 0)
                return;
            Apply(s => s with { Life = CompanionRoutines.Remember(s.Life, DateTimeOffset.UtcNow, "A moment together", note.Text.Trim()) });
            Populate();
        });

        Check(routines, "Pause care needs while PawPal is closed", preferences.GentleCare, v => Apply(s => s with { GentleCare = v }));
        Check(routines, "Enable quiet hours", preferences.QuietHours, v => Apply(s => s with { QuietHours = v }));
        Check(routines, "Hide the pet during quiet hours", preferences.QuietHide, v => Apply(s => s with { QuietHide = v }));
        var start = Field(routines, "Quiet hours start (HH:mm)", FormatTime(preferences.QuietStart), 5);
        var end = Field(routines, "Quiet hours end (HH:mm)", FormatTime(preferences.QuietEnd), 5);
        Button(routines, "Save quiet hours", () =>
        {
            if (!ReadTime(start.Text, out int from) || !ReadTime(end.Text, out int to) || from == to)
                status.Text = "Enter two different times in 24-hour HH:mm format.";
            else
                Apply(s => s with { QuietStart = from, QuietEnd = to });
        });
        Check(routines, "Play pet sounds", preferences.Sounds, v => Apply(s => s with { Sounds = v }));
        var volume = Field(routines, "Pet volume (0–100)", preferences.Volume.ToString(CultureInfo.InvariantCulture), 3);
        Button(routines, "Save volume", () =>
        {
            if (int.TryParse(volume.Text, out int value) && value is >= 0 and <= 100)
                Apply(s => s with { Volume = value });
            else
                status.Text = "Enter a volume between 0 and 100.";
        });
        Check(routines, "Show reminders above the pet when visible", preferences.ReminderBubble,
            v => Apply(s => s with { ReminderBubble = v }));
        var reminderTime = Field(routines, "Daily reminder time (HH:mm)", "18:00", 5);
        var kind = Select(routines, "Reminder", new[] { "Feed", "Play", "Check in" }, "Feed");
        Button(routines, "Add reminder", () =>
        {
            if (!ReadTime(reminderTime.Text, out int minute) || kind.SelectedItem is not string activity
                || session.Settings.Reminders.Length >= 8)
            {
                status.Text = "Enter a valid time. PawPal can keep up to eight reminders.";
                return;
            }
            var item = new Reminder(minute, activity);
            if (!session.Settings.Reminders.Contains(item))
                Apply(s => s with { Reminders = [..s.Reminders, item] });
            Populate();
        });
        foreach (var reminder in preferences.Reminders)
            Button(routines, $"Remove {FormatTime(reminder.Minute)} · {reminder.Activity}", () =>
            {
                Apply(s => s with { Reminders = s.Reminders.Where(item => item != reminder).ToArray() });
                Populate();
            });

        var habitatName = Field(rooms, "Save the current habitat as", "", 24);
        Button(rooms, "Save habitat", () =>
        {
            session.SaveHabitat(habitatName.Text.Trim());
            Populate();
        });
        foreach (var habitat in preferences.Habitats)
            Button(rooms, $"Use {habitat.Name}", () => { session.LoadHabitat(habitat); Populate(); });
        Hint(rooms, "Give the room up to three objects. Set each position from 0% at the left to 100% at the right.");
        var slots = Enumerable.Range(0, 3).Select(index =>
        {
            RoomItem? item = preferences.Room.ElementAtOrDefault(index);
            var choice = Select(rooms, $"Object {index + 1}", Enum.GetValues<HabitatItem>(), item?.Item ?? HabitatItem.None);
            var position = Field(rooms, "Position (%)", (item?.Position ?? index * 50).ToString(CultureInfo.InvariantCulture), 3);
            var color = Select(rooms, "Color", Enum.GetValues<RoomColor>(), item?.Color ?? RoomColor.Original);
            return (choice, position, color, depth: item?.Depth ?? 100);
        }).ToArray();
        Button(rooms, "Save room layout", () =>
        {
            var items = new System.Collections.Generic.List<RoomItem>();
            foreach (var (choice, position, color, depth) in slots)
            {
                if (choice.SelectedItem is not HabitatItem item || item == HabitatItem.None)
                    continue;
                if (!int.TryParse(position.Text, out int value) || value is < 0 or > 100 || items.Any(other => other.Position == value && other.Depth == depth))
                {
                    status.Text = "Give each object a different position between 0 and 100.";
                    return;
                }
                items.Add(new(item, value, (RoomColor)color.SelectedItem, depth));
            }
            var combined = items.Concat(session.Settings.Room.Skip(slots.Length)).ToArray();
            if (combined.Select(item => (item.Position, item.Depth)).Distinct().Count() != combined.Length)
            {
                status.Text = "Two objects share a position. Move one in the interactive habitat editor.";
                return;
            }
            Apply(s => s with { Room = combined });
        });

        Hint(files, "A backup includes your pets, their progress, habitats, and settings. It is saved as a file on this device.");
        Button(files, "Export full backup", Export);
        Button(files, "Restore full backup", Restore);
        options.SelectedIndex = selected;
    }

    private void Export()
    {
        var dialog = new SaveFileDialog { Filter = BackupFilter, FileName = "PawPal.pawpal.json" };
        if (dialog.ShowDialog(this) != true)
            return;
        try
        {
            session.ExportBackup(dialog.FileName);
            status.Text = "PawPal backup saved.";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            status.Text = "PawPal could not write the backup to this location.";
        }
    }

    private void Restore()
    {
        var dialog = new OpenFileDialog { Filter = BackupFilter };
        if (dialog.ShowDialog(this) != true)
            return;
        Preferences backup;
        try { backup = session.ReadBackup(dialog.FileName); }
        catch (InvalidDataException)
        {
            status.Text = "This file is not a valid PawPal backup.";
            return;
        }
        string pets = string.Join(", ", new[] { backup.Name, backup.OtherPet?.Name }.Where(name => !string.IsNullOrEmpty(name)));
        string summary = $"Companions: {(pets.Length == 0 ? "none" : pets)}\nSaved habitats: {backup.Habitats.Length}\n\nRestore this backup and replace your current PawPal data?";
        if (MessageBox.Show(this, summary, "Restore PawPal backup", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;
        if (backup.GentleCare)
            backup = backup with { Care = backup.Care with { UpdatedAt = DateTimeOffset.UtcNow } };
        session.Apply(backup, "PawPal backup restored.", resetCompanion: true);
        status.Text = session.Settings == backup ? "PawPal backup restored." : "PawPal could not save the restored data.";
        Populate();
    }

    private void Apply(Func<Preferences, Preferences> update)
    {
        var preference = update(session.Settings);
        session.Apply(preference, "Companion settings saved.");
        status.Text = session.Settings == preference ? "Saved." : "PawPal could not save this change.";
    }

    private StackPanel Page(string title)
    {
        var content = new StackPanel { Margin = new(12) };
        options.Items.Add(new TabItem { Header = title, Content = new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
        return content;
    }

    private static void Label(Panel panel, string text) => panel.Children.Add(new TextBlock { Text = text, Margin = new(0, 12, 0, 4), TextWrapping = TextWrapping.Wrap });
    private static void Hint(Panel panel, string text) => panel.Children.Add(new TextBlock { Text = text, Margin = new(0, 5, 0, 7), TextWrapping = TextWrapping.Wrap });

    private static TextBox Field(Panel panel, string text, string value, int maxLength)
    {
        var field = new TextBox { Text = value, MaxLength = maxLength };
        panel.Children.Add(new Label { Content = text, Target = field });
        panel.Children.Add(field);
        return field;
    }

    private static ComboBox Select<T>(Panel panel, string title, T[] values, T current)
    {
        var field = new ComboBox { ItemsSource = values, SelectedItem = current };
        panel.Children.Add(new Label { Content = title, Target = field });
        panel.Children.Add(field);
        return field;
    }

    private static CheckBox Check(Panel panel, string title, bool value, Action<bool> change)
    {
        var field = new CheckBox { Content = title, IsChecked = value };
        field.Checked += (_, _) => change(true);
        field.Unchecked += (_, _) => change(false);
        panel.Children.Add(field);
        return field;
    }

    private static Button Button(Panel panel, string title, Action run)
    {
        var button = new Button { Content = title, Margin = new(0, 7, 0, 4), HorizontalAlignment = HorizontalAlignment.Left };
        button.Click += (_, _) => run();
        panel.Children.Add(button);
        return button;
    }

    private static string FormatTime(int minute) => $"{minute / 60:00}:{minute % 60:00}";

    private static bool ReadTime(string text, out int minute)
    {
        bool valid = TimeOnly.TryParseExact(text, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time);
        minute = time.Hour * 60 + time.Minute;
        return valid;
    }
}
