// SPDX-License-Identifier: Apache-2.0
using System;
using System.Collections.Generic;
using System.ComponentModel;
using Stopwatch = System.Diagnostics.Stopwatch;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PawPal.Core;
using PawPal.Engine;
using PawPal.Infrastructure;
using PawPal.Windows;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace PawPal;

internal sealed partial class CompanionSession : IDisposable
{
    private readonly Application application;
    private readonly PreferenceStore store = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PawPal"));
    private readonly MainViewModel model = new();
    private readonly Companion companion = new(Random.Shared);
    private readonly SpriteAnimation animation = new();
    private readonly Overlay overlay;
    private readonly Overlay furnitureOverlay;
    private readonly DispatcherTimer tick;
    private readonly DispatcherTimer monitorTick;
    private readonly Forms.NotifyIcon tray;
    private readonly Forms.ToolStripMenuItem hideItem;
    private readonly Forms.ToolStripMenuItem clickItem;
    private long timestamp = Stopwatch.GetTimestamp();
    private HabitatEditor? editor;
    private DesktopMonitor? editingMonitor;
    private bool failedOverlay;
    private long careTimestamp = Stopwatch.GetTimestamp();
    private Mood? lastMood;
    private readonly FocusTimer focus = new(TimeProvider.System);

    public MainWindow Dashboard { get; }
    public Drawing.Icon Icon { get; }
    public IReadOnlyList<DesktopMonitor> Monitors { get; private set; } = [];
    public Preferences Settings { get; private set; }
    public bool Exiting { get; private set; }

    public CompanionSession(Application application)
    {
        this.application = application;
        var loaded = store.Load();
        Settings = loaded.Preferences;
        if (Settings.Name.Length != 0 && (Settings.Care.UpdatedAt == default || Settings.GentleCare))
            Settings = Settings with { Care = Settings.Care with { UpdatedAt = DateTimeOffset.UtcNow } };
        DashboardTheme.Apply(application.Resources, Settings.Theme);
        using var iconStream = typeof(CompanionSession).Assembly.GetManifestResourceStream("pawpal.ico")!;
        Icon = new Drawing.Icon(iconStream);
        Dashboard = new(this, model);
        overlay = new(Open) { Icon = Icon.ToBitmapSource(), PlayAt = x => StartToy(x) };
        otherOverlay = new(Open, title: "PawPal shared companion");
        toyOverlay = new(Open, title: "PawPal play toy");
        roomOverlays = [new(Open, true), new(Open, true), new(Open, true)];
        furnitureOverlay = new(Open, furniture: true);
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open PawPal", null, (_, _) => Open());
        hideItem = new Forms.ToolStripMenuItem("Hide companion", null, (_, _) => ToggleVisibility());
        clickItem = new Forms.ToolStripMenuItem("Full click-through", null, (_, _) =>
            Apply(Settings with { ClickThrough = !Settings.ClickThrough },
                Settings.ClickThrough ? "Companion interaction restored." : "Full click-through enabled."));
        menu.Items.Add(hideItem);
        menu.Items.Add(clickItem);
        menu.Items.Add("Edit habitat", null, (_, _) => EditHabitat(null));
        menu.Items.Add("Feed", null, (_, _) => CareFor(CareAction.Feed));
        menu.Items.Add("Play", null, (_, _) => CareFor(CareAction.Play));
        menu.Items.Add("Talk", null, (_, _) => CareFor(CareAction.Talk));
        menu.Items.Add("Take a nap", null, (_, _) => CareFor(CareAction.Nap));
        menu.Items.Add("Start or end focus", null, (_, _) => ToggleFocus());
        switchPet.Click += (_, _) => SwitchCompanion();
        menu.Items.Add(switchPet);
        menu.Items.Add(savedHabitats);
        menu.Items.Add("Play with a toy", null, (_, _) => StartToy());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Exit PawPal", null, (_, _) => Exit());
        tray = new Forms.NotifyIcon
        {
            Icon = Icon,
            Text = "PawPal",
            ContextMenuStrip = menu,
            Visible = true
        };
        tray.DoubleClick += (_, _) => Open();
        UpdateTray();

        companion.Reset();
        RefreshMonitors();
        RefreshCare();
        if (loaded.Message is { } recovery)
            model.ShowStatus(recovery);
        else if (Settings.Name.Length != 0)
        {
            var local = DateTimeOffset.Now;
            model.ShowStatus(CompanionRoutines.Welcome(PetProfile.From(Settings), local));
            companion.React(local.Hour < 10 || local.Month == 12 && local.Hour >= 17 ? Activity.Yawn
                : Settings.Species == Species.Dog ? Activity.Trick : Activity.Greet);
        }
        tick = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(100) };
        tick.Tick += Render;
        monitorTick = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(3) };
        monitorTick.Tick += (_, _) => RefreshMonitors();
        tick.Start();
        monitorTick.Start();
    }

    public void Open()
    {
        Dashboard.Show();
        if (Dashboard.WindowState == WindowState.Minimized)
            Dashboard.WindowState = WindowState.Normal;
        Dashboard.Activate();
    }

    public void ToggleVisibility()
    {
        if (Settings.Name.Length == 0)
        {
            Open();
            model.ShowStatus("Choose a companion first.");
            return;
        }
        Apply(Settings with { Hidden = !Settings.Hidden },
            Settings.Hidden ? "Your pet is back on the desktop." : "Your pet is tucked away in the tray.");
    }

    private void UpdateTray()
    {
        hideItem.Text = Settings.Hidden ? "Show companion" : "Hide companion";
        hideItem.Enabled = Settings.Name.Length != 0;
        clickItem.Checked = Settings.ClickThrough;
        switchPet.Enabled = Settings.OtherPet is not null;
        savedHabitats.Enabled = Settings.Habitats.Length != 0;
        while (savedHabitats.DropDownItems.Count > 0)
        {
            var previous = savedHabitats.DropDownItems[0];
            savedHabitats.DropDownItems.RemoveAt(0);
            previous.Dispose();
        }
        foreach (var habitat in Settings.Habitats)
            savedHabitats.DropDownItems.Add(habitat.Name, null, (_, _) => LoadHabitat(habitat));
    }

    public void Apply(Preferences replacement, string status, bool resetCompanion = false)
    {
        try
        {
            if (replacement != Settings)
                store.Save(replacement);
            if (replacement.Theme != Settings.Theme)
                DashboardTheme.Apply(application.Resources, replacement.Theme);
            Settings = replacement;
            if (resetCompanion)
            {
                companion.Reset();
                second.Reset();
                toyUntil = default;
                pairRestPending = false;
                lastMood = null;
            }
            model.ShowStatus(status);
            failedOverlay = false;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            model.ShowStatus("PawPal could not save the change. Check access to your local PawPal folder and try again.");
        }

        Dashboard.UpdatePreferences(resetForm: resetCompanion && Settings == replacement);
        UpdateTray();
        RefreshCare();
    }

    public void CareFor(CareAction action)
    {
        if (Settings.Name.Length == 0)
        {
            Open();
            model.ShowStatus("Choose a companion first.");
            return;
        }

        var previous = Settings.Care;
        var (state, reply) = Care.Interact(previous, action, DateTimeOffset.UtcNow);
        if (action == CareAction.Talk && Care.GetMood(previous) == Mood.Happy && Settings.Greeting.Length != 0)
            reply = Settings.Greeting;
        if (action == CareAction.Talk && reply == Care.Describe(previous) && previous.Bond >= 3 && Settings.Room.Length != 0)
            reply = Settings.Species == Species.Cat ? "I found a new spot to explore." : "Can we play by the furniture?";
        var life = Settings.Life;
        if (action == CareAction.Nap && previous.Journal.All(entry => entry.Moment != CareMoment.Napped)
            && life.Memories.All(memory => memory.Title != "First nap"))
            life = CompanionRoutines.Remember(life, DateTimeOffset.UtcNow, "First nap");
        if (action == CareAction.Talk && reply.StartsWith("It’s our adoption anniversary", StringComparison.Ordinal)
            && life.Memories.All(memory => memory.Title != "Adoption anniversary" || memory.When.Year != DateTimeOffset.UtcNow.Year))
            life = CompanionRoutines.Remember(life, DateTimeOffset.UtcNow, "Adoption anniversary");
        Apply(Settings with { Care = state, Life = life }, $"{Settings.Name}: {reply}");
        if (Settings.Care == state)
        {
            if (action == CareAction.Nap)
                companion.Rest();
            else if (action == CareAction.Play && !ReferenceEquals(state.Journal, previous.Journal)
                     && !Settings.ReducedMotion && !focus.IsRunning)
                companion.Play();
            else if (!focus.IsRunning && action is CareAction.Feed or CareAction.Talk)
                companion.React(action == CareAction.Feed ? Activity.Eat : Activity.Greet);
            model.ShowCare(state, reply);
            PlaySound(Settings.Species, (int)action);
        }
    }

    public void ToggleFocus()
    {
        if (focus.IsRunning)
        {
            focus.Stop();
            model.ShowStatus("Focus session ended.");
        }
        else
        {
            focus.Start();
            if (Settings.Life.FocusSessions >= 2 && ActiveMonitor is { } monitor)
            {
                var region = ResolveRegion(monitor);
                var usual = Settings.Room.FirstOrDefault(item => item.Item is HabitatItem.Cushion or HabitatItem.DogBed);
                companion.Chase(usual is null ? region.Right - 28 : CompanionRoutines.PlaceRoomItem(region, usual).X);
            }
            else
                companion.Rest();
            second.Rest();
            model.ShowStatus(Settings.Life.FocusSessions >= 2 ? $"{Settings.Name} goes to their usual spot." : "25 minutes of quiet company.");
            pairRestPending = false;
        }
        model.ShowFocus(focus);
    }

    private void RefreshFocus()
    {
        if (!focus.IsRunning)
            return;
        if (focus.Remaining == TimeSpan.Zero)
        {
            focus.Stop();
            companion.React(Activity.Yawn);
            if (Settings.Name.Length != 0)
            {
                var life = Settings.Life with { FocusSessions = Math.Min(9999, Settings.Life.FocusSessions + 1) };
                if (life.FocusSessions is 1 or 3)
                    life = CompanionRoutines.Remember(life, DateTimeOffset.UtcNow, life.FocusSessions == 1 ? "First focus session" : "Collar unlocked");
                Apply(Settings with { Life = life }, "Focus session complete. Time for a stretch.");
            }
            else
                model.ShowStatus("Focus session complete.");
        }
        model.ShowFocus(focus);
    }

    private void RefreshCare()
    {
        if (Settings.Name.Length == 0)
            return;
        var state = Care.Advance(Settings.Care, DateTimeOffset.UtcNow);
        var mood = Care.GetMood(state);
        if (mood != lastMood)
        {
            lastMood = mood;
            model.ShowCare(state, Care.Describe(state));
            if (!IsQuiet && !focus.IsRunning && DateTimeOffset.UtcNow >= toyUntil)
                companion.React(mood switch
                {
                    Mood.Sleepy => Activity.Yawn, Mood.Bored => Activity.Nudge,
                    Mood.Hungry => Activity.Eat, _ => Activity.Greet
                });
        }
        else
            model.ShowCare(state);
    }

    private void RefreshMonitors()
    {
        var current = DesktopWindows.GetMonitors().Where(monitor => Habitat.IsUsable(monitor.WorkArea)).ToArray();
        if (!current.SequenceEqual(Monitors))
        {
            Monitors = current;
            failedOverlay = false;
            Dashboard.UpdateMonitors();
            if (editor is { IsVisible: true } && editingMonitor is { } original && !current.Contains(original))
            {
                editor.DialogResult = false;
                model.ShowStatus("The display changed. Open the habitat editor again to use the new work area.");
            }
        }
    }

    private DesktopMonitor? ActiveMonitor => Monitors.FirstOrDefault(monitor => monitor.Device == Settings.Monitor)
                                             ?? Monitors.FirstOrDefault();

    private PixelRect ResolveRegion(DesktopMonitor monitor)
    {
        if (monitor.Device == Settings.Monitor && Settings.Region is { } saved)
            return saved.FitInside(monitor.WorkArea);
        return Habitat.Preset(monitor.WorkArea, HabitatCorner.BottomRight);
    }

    public void SetPreset(DesktopMonitor monitor, HabitatCorner corner)
    {
        string device = monitor.Device;
        RefreshMonitors();
        if (Monitors.FirstOrDefault(item => item.Device == device) is { } current)
            Apply(Settings with { Monitor = device, Region = Habitat.Preset(current.WorkArea, corner) },
                "Your corner habitat is ready.");
        else
            model.ShowStatus("That display is unavailable. Choose a connected display.");
    }

    public void EditHabitat(DesktopMonitor? chosen)
    {
        if (editor is not null)
            return;
        RefreshMonitors();
        var monitor = Monitors.FirstOrDefault(item => item.Device == chosen?.Device) ?? ActiveMonitor;
        if (monitor is null)
        {
            Open();
            model.ShowStatus("No display has enough space for a habitat.");
            return;
        }

        bool dashboardWasVisible = Dashboard.IsVisible;
        Dashboard.Hide();
        overlay.Hide();
        furnitureOverlay.Hide();
        HideLifeOverlays();
        try
        {
            editor = new HabitatEditor(monitor, ResolveRegion(monitor), Settings);
            editingMonitor = monitor;
            if (editor.ShowDialog() == true)
            {
                RefreshMonitors();
                if (Monitors.FirstOrDefault(item => item.Device == monitor.Device) is { } current)
                    Apply(Settings with { Monitor = current.Device, Region = editor.Region.FitInside(current.WorkArea) },
                        "Your custom habitat is ready.");
                else
                    model.ShowStatus("That display was disconnected before the habitat could be saved.");
            }
        }
        finally
        {
            editor = null;
            editingMonitor = null;
            if (dashboardWasVisible && !Exiting)
                Open();
        }
    }

    private void Render(object? sender, EventArgs e)
    {
        long now = Stopwatch.GetTimestamp();
        TimeSpan elapsed = Stopwatch.GetElapsedTime(timestamp, now);
        timestamp = now;
        Dashboard.PreviewTick(elapsed);
        RefreshFocus();
        if (Stopwatch.GetElapsedTime(careTimestamp, now) >= TimeSpan.FromSeconds(15))
        {
            careTimestamp = now;
            RefreshCare();
            CheckReminders(DateTimeOffset.Now);
        }
        if (editor is not null || Settings.Hidden || Settings.Name.Length == 0 || (IsQuiet && Settings.QuietHide) || failedOverlay || ActiveMonitor is not { } monitor)
        {
            if (overlay.IsVisible)
                overlay.Hide();
            if (furnitureOverlay.IsVisible)
                furnitureOverlay.Hide();
            HideLifeOverlays();
            SetTickInterval(250);
            return;
        }

        bool reduce = Settings.ReducedMotion || IsQuiet || (focus.IsRunning && companion.Activity != Activity.Walk);
        try
        {
            RenderCompanions(ResolveRegion(monitor), elapsed, reduce, DateTimeOffset.UtcNow);
            if (focus.IsRunning && companion.Arrived)
                companion.Rest();
            SetTickInterval(reduce ? 250 : companion.Activity == Activity.Walk || second.Activity == Activity.Walk ? 33 : 100);
        }
        catch (Win32Exception)
        {
            failedOverlay = true;
            overlay.Hide();
            furnitureOverlay.Hide();
            HideLifeOverlays();
            model.ShowStatus("Windows could not place the companion. Choose a habitat or change a desktop setting to retry.");
        }
    }

    private void SetTickInterval(int milliseconds)
    {
        TimeSpan interval = TimeSpan.FromMilliseconds(milliseconds);
        if (tick.Interval != interval)
            tick.Interval = interval;
    }

    private void Exit()
    {
        if (Settings.Name.Length != 0)
            Apply(Settings with { Care = Care.Advance(Settings.Care, DateTimeOffset.UtcNow) }, "Companion saved.");
        Exiting = true;
        application.Shutdown();
    }

    public void Dispose()
    {
        tick.Stop();
        monitorTick.Stop();
        tray.Visible = false;
        tray.ContextMenuStrip?.Dispose();
        tray.Dispose();
        player?.Dispose();
        wave?.Dispose();
        Icon.Dispose();
    }
}

internal static class IconExtensions
{
    public static BitmapSource ToBitmapSource(this Drawing.Icon icon) =>
        Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
}
