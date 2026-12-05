// SPDX-License-Identifier: Apache-2.0
using System;
using System.Collections.Generic;
using System.ComponentModel;
using Stopwatch = System.Diagnostics.Stopwatch;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security;
using System.Media;
using System.Text;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using PawPal.Core;
using PawPal.Engine;
using PawPal.Infrastructure;
using PawPal.Windows;

namespace PawPal;

internal sealed class CompanionSession : IDisposable
{
    private readonly System.Windows.Application application;

    private readonly PreferenceStore store;
    private readonly string? customDataDirectory;

    private readonly MainViewModel model = new MainViewModel();

    private readonly Companion companion = new Companion(Random.Shared);

    private readonly SpriteAnimation animation = new SpriteAnimation();

    private readonly Overlay overlay;

    private readonly Overlay furnitureOverlay;

    private readonly DispatcherTimer tick;

    private readonly DispatcherTimer monitorTick;

    private readonly NotifyIcon tray;

    private readonly ToolStripMenuItem hideItem;

    private readonly ToolStripMenuItem clickItem;

    private long timestamp = Stopwatch.GetTimestamp();

    private HabitatEditor? editor;

    private DesktopMonitor? editingMonitor;

    private bool failedOverlay;

    private long careTimestamp = Stopwatch.GetTimestamp();

    private Mood? lastMood;

    private readonly FocusTimer focus = new FocusTimer(TimeProvider.System);

    private Overlay otherOverlay;

    private Overlay toyOverlay;

    private Overlay[] roomOverlays = Array.Empty<Overlay>();

    private readonly Companion second = new Companion(Random.Shared);

    private readonly SpriteAnimation secondAnimation = new SpriteAnimation();

    private readonly HashSet<Reminder> delivered = new HashSet<Reminder>();

    private DateOnly reminderDay;

    private DateTimeOffset toyUntil;

    private DateTimeOffset roomReactionAt;

    private int toyX;

    private bool pairRestPending;

    private bool secondToyTurn;

    private SoundPlayer? player;

    private MemoryStream? wave;

    private readonly ToolStripMenuItem savedHabitats = new ToolStripMenuItem("Saved habitats");

    private readonly ToolStripMenuItem switchPet = new ToolStripMenuItem("Switch companion");

    private HwndSource? shortcuts;

    private AppPetRule? activeRule;

    private bool foregroundFullscreen;

    private bool battery;

    private DateTimeOffset nextSurprise = DateTimeOffset.UtcNow.AddMinutes(2.0);

    private DateTimeOffset platformUntil;

    private int platformLift;

    private DateTimeOffset burrowUntil;

    private HabitatItem burrowKind;

    private DateTimeOffset doorCooldown;

    private const string StartupRegistry = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

    private DateTimeOffset visitorUntil;

    private RoomItem? roomTarget;

    private RoomItem? secondRoomTarget;

    private DateTimeOffset nextHomeVisit = DateTimeOffset.UtcNow.AddSeconds(12.0);

    private DateTimeOffset nextSecondHomeVisit = DateTimeOffset.UtcNow.AddSeconds(17.0);

    private DateTimeOffset secondBurrowUntil;

    public MainWindow Dashboard { get; }

    public Icon Icon { get; }

    public IReadOnlyList<DesktopMonitor> Monitors { get; private set; } = Array.Empty<DesktopMonitor>();

    public Preferences Settings { get; private set; }

    public bool Exiting { get; private set; }

    private DesktopMonitor? ActiveMonitor => Monitors.FirstOrDefault((DesktopMonitor monitor) => monitor.Device == Settings.Monitor) ?? Monitors.FirstOrDefault();

    private bool IsQuiet => CompanionRoutines.IsQuiet(Settings, DateTimeOffset.Now);

    public bool? StartsWithWindows
    {
        get
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(StartupRegistry);
                return key?.GetValue("PawPal") is string;
            }
            catch (Exception error) when (error is SecurityException or UnauthorizedAccessException or IOException)
            {
                return null;
            }
        }
    }

    public CompanionSession(System.Windows.Application application, string? dataDirectory)
    {
        this.application = application;
        customDataDirectory = dataDirectory;
        store = new PreferenceStore(dataDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PawPal"));
        LoadResult loadResult = store.Load();
        Settings = loadResult.Preferences;
        if (Settings.Name.Length != 0 && (Settings.Care.UpdatedAt == default(DateTimeOffset) || Settings.GentleCare))
        {
            Settings = Settings with
            {
                Care = Settings.Care with
                {
                    UpdatedAt = DateTimeOffset.UtcNow
                }
            };
        }
        DashboardTheme.Apply(application.Resources, Settings.Theme);
        using Stream stream = typeof(CompanionSession).Assembly.GetManifestResourceStream("pawpal.ico") ?? throw new InvalidOperationException("The PawPal icon resource is missing.");
        Icon = new Icon(stream);
        Dashboard = new MainWindow(this, model);
        overlay = new Overlay(Open)
        {
            Icon = Icon.ToBitmapSource(),
            PlayAt = delegate(int x)
            {
                StartToy(x);
            },
            Stroke = PetStroke,
            Blanket = PutOnBlanket
        };
        otherOverlay = new Overlay(Open, furniture: false, "PawPal shared companion");
        toyOverlay = new Overlay(Open, furniture: false, "PawPal play toy");
        roomOverlays = (from _ in Enumerable.Range(0, 8)
            select new Overlay(Open, furniture: true)).ToArray();
        furnitureOverlay = new Overlay(Open, furniture: true);
        ContextMenuStrip contextMenuStrip = new ContextMenuStrip
        {
            Items = {
            {
                "Open PawPal",
                (Image?)null,
                (EventHandler?)delegate
                {
                    Open();
                }
            } }
        };
        hideItem = new ToolStripMenuItem("Hide companion", null, delegate
        {
            ToggleVisibility();
        });
        clickItem = new ToolStripMenuItem("Full click-through", null, delegate
        {
            Apply(Settings with
            {
                ClickThrough = !Settings.ClickThrough
            }, Settings.ClickThrough ? "Companion interaction restored." : "Full click-through enabled.");
        });
        contextMenuStrip.Items.Add(hideItem);
        contextMenuStrip.Items.Add(clickItem);
        contextMenuStrip.Items.Add("Edit habitat", null, delegate
        {
            EditHabitat(null);
        });
        contextMenuStrip.Items.Add("Feed", null, delegate
        {
            CareFor(CareAction.Feed);
        });
        contextMenuStrip.Items.Add("Play", null, delegate
        {
            CareFor(CareAction.Play);
        });
        contextMenuStrip.Items.Add("Talk", null, delegate
        {
            CareFor(CareAction.Talk);
        });
        contextMenuStrip.Items.Add("Take a nap", null, delegate
        {
            CareFor(CareAction.Nap);
        });
        contextMenuStrip.Items.Add("Start or end focus", null, delegate
        {
            ToggleFocus();
        });
        switchPet.Click += delegate
        {
            SwitchCompanion();
        };
        contextMenuStrip.Items.Add(switchPet);
        contextMenuStrip.Items.Add(savedHabitats);
        contextMenuStrip.Items.Add("Play with a toy", null, delegate
        {
            StartToy();
        });
        contextMenuStrip.Items.Add("Playroom", null, delegate
        {
            OpenPlayroom();
        });
        contextMenuStrip.Items.Add(new ToolStripSeparator());
        contextMenuStrip.Items.Add("Exit PawPal", null, delegate
        {
            Exit();
        });
        tray = new NotifyIcon
        {
            Icon = Icon,
            Text = "PawPal",
            ContextMenuStrip = contextMenuStrip,
            Visible = true
        };
        tray.DoubleClick += delegate
        {
            Open();
        };
        UpdateTray();
        companion.Reset();
        RefreshMonitors();
        RefreshCare();
        string? message = loadResult.Message;
        if (message != null)
        {
            model.ShowStatus(message);
        }
        else if (Settings.Name.Length != 0)
        {
            DateTimeOffset now = DateTimeOffset.Now;
            model.ShowStatus(CompanionRoutines.Welcome(PetProfile.From(Settings), now));
            companion.React((now.Hour < 10 || (now.Month == 12 && now.Hour >= 17)) ? Activity.Yawn : ((Settings.Species == Species.Dog) ? Activity.Trick : Activity.Greet));
        }
        tick = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(100L)
        };
        tick.Tick += Render;
        monitorTick = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(3L)
        };
        monitorTick.Tick += delegate
        {
            RefreshMonitors();
            UpdateDesktopAutomation();
        };
        UpdateShortcuts();
        UpdateDesktopAutomation();
        tick.Start();
        monitorTick.Start();
    }

    public void Open()
    {
        Dashboard.Show();
        if (Dashboard.WindowState == WindowState.Minimized)
        {
            Dashboard.WindowState = WindowState.Normal;
        }
        Dashboard.Activate();
    }

    public void ToggleVisibility()
    {
        if (Settings.Name.Length == 0)
        {
            Open();
            model.ShowStatus("Choose a companion first.");
        }
        else
        {
            Apply(Settings with
            {
                Hidden = !Settings.Hidden
            }, Settings.Hidden ? "Your pet is back on the desktop." : "Your pet is tucked away in the tray.");
        }
    }

    private void UpdateTray()
    {
        hideItem.Text = (Settings.Hidden ? "Show companion" : "Hide companion");
        hideItem.Enabled = Settings.Name.Length != 0;
        clickItem.Checked = Settings.ClickThrough;
        switchPet.Enabled = Settings.OtherPet is not null;
        savedHabitats.Enabled = Settings.Habitats.Length != 0;
        while (savedHabitats.DropDownItems.Count > 0)
        {
            ToolStripItem toolStripItem = savedHabitats.DropDownItems[0];
            savedHabitats.DropDownItems.RemoveAt(0);
            toolStripItem.Dispose();
        }
        SavedHabitat[] habitats = Settings.Habitats;
        foreach (SavedHabitat habitat in habitats)
        {
            savedHabitats.DropDownItems.Add(habitat.Name, null, delegate
            {
                LoadHabitat(habitat);
            });
        }
    }

    public void Apply(Preferences replacement, string status, bool resetCompanion = false)
    {
        try
        {
            if (replacement != Settings)
            {
                store.Save(replacement);
            }
            if (replacement.Theme != Settings.Theme)
            {
                DashboardTheme.Apply(application.Resources, replacement.Theme);
            }
            bool num = Settings.Automation.GlobalShortcuts != replacement.Automation.GlobalShortcuts;
            Settings = replacement;
            if (num)
            {
                UpdateShortcuts();
            }
            if (resetCompanion)
            {
                companion.Reset();
                second.Reset();
                toyUntil = default(DateTimeOffset);
                roomTarget = null;
                secondRoomTarget = null;
                pairRestPending = false;
                lastMood = null;
            }
            model.ShowStatus(status);
            failedOverlay = false;
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
        {
            model.ShowStatus("PawPal could not save the change. Check access to your local PawPal folder and try again.");
        }
        Dashboard.UpdatePreferences(resetCompanion && Settings == replacement);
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
        CareState care = Settings.Care;
        var (careState, text) = Care.Interact(care, action, DateTimeOffset.UtcNow);
        if (action == CareAction.Talk && Care.GetMood(care) == Mood.Happy && Settings.Greeting.Length != 0)
        {
            text = Settings.Greeting;
        }
        if (action == CareAction.Talk && text == Care.Describe(care) && care.Bond >= 3 && Settings.Room.Length != 0)
        {
            text = ((Settings.Species == Species.Cat) ? "I found a new spot to explore." : "Can we play by the furniture?");
        }
        CompanionLife companionLife = Settings.Life;
        if (action == CareAction.Nap && care.Journal.All((BondEntry entry) => entry.Moment != CareMoment.Napped) && companionLife.Memories.All((Memory memory) => memory.Title != "First nap"))
        {
            companionLife = CompanionRoutines.Remember(companionLife, DateTimeOffset.UtcNow, "First nap");
        }
        if (action == CareAction.Talk && text.StartsWith("It’s our adoption anniversary", StringComparison.Ordinal) && companionLife.Memories.All((Memory memory) => memory.Title != "Adoption anniversary" || memory.When.Year != DateTimeOffset.UtcNow.Year))
        {
            companionLife = CompanionRoutines.Remember(companionLife, DateTimeOffset.UtcNow, "Adoption anniversary");
        }
        Apply(Settings with
        {
            Care = careState,
            Life = companionLife
        }, Settings.Name + ": " + text);
        if (!(Settings.Care == careState))
        {
            return;
        }
        if (action == CareAction.Nap)
        {
            companion.Rest();
        }
        else if (action == CareAction.Play && careState.Journal != care.Journal && !Settings.ReducedMotion && !focus.IsRunning)
        {
            companion.Play();
        }
        else
        {
            bool flag = !focus.IsRunning;
            if (flag)
            {
                bool flag2 = ((action == CareAction.Feed || action == CareAction.Talk) ? true : false);
                flag = flag2;
            }
            if (flag)
            {
                companion.React((action == CareAction.Feed) ? Activity.Eat : Activity.Greet);
            }
        }
        model.ShowCare(careState, text);
        PlaySound(Settings.Species, (int)action);
    }

    public void ToggleFocus()
    {
        if (focus.IsRunning)
        {
            focus.Stop();
            model.ShowStatus("Focus session ended.");
            goto IL_0119;
        }
        focus.Start();
        if (Settings.Life.FocusSessions >= 2)
        {
            DesktopMonitor? activeMonitor = ActiveMonitor;
            if (activeMonitor is not null)
            {
                PixelRect region = ResolveRegion(activeMonitor);
                RoomItem? roomItem = Settings.Room.FirstOrDefault(delegate(RoomItem item)
                {
                    HabitatItem item2 = item.Item;
                    return (item2 == HabitatItem.Cushion || item2 == HabitatItem.DogBed) ? true : false;
                });
                companion.Chase((roomItem is null) ? (region.Right - 28) : CompanionRoutines.PlaceRoomItem(region, roomItem).X);
                goto IL_00cd;
            }
        }
        companion.Rest();
        goto IL_00cd;
        IL_00cd:
        second.Rest();
        model.ShowStatus((Settings.Life.FocusSessions >= 2) ? (Settings.Name + " goes to their usual spot.") : "25 minutes of quiet company.");
        pairRestPending = false;
        goto IL_0119;
        IL_0119:
        model.ShowFocus(focus);
    }

    private void RefreshFocus()
    {
        if (!focus.IsRunning)
        {
            return;
        }
        if (focus.Remaining == TimeSpan.Zero)
        {
            focus.Stop();
            companion.React(Activity.Yawn);
            if (Settings.Name.Length != 0)
            {
                CompanionLife companionLife = Settings.Life with
                {
                    FocusSessions = Math.Min(9999, Settings.Life.FocusSessions + 1)
                };
                int focusSessions = companionLife.FocusSessions;
                if ((focusSessions == 1 || focusSessions == 3) ? true : false)
                {
                    companionLife = CompanionRoutines.Remember(companionLife, DateTimeOffset.UtcNow, (companionLife.FocusSessions == 1) ? "First focus session" : "Collar unlocked");
                }
                Apply(Settings with
                {
                    Life = companionLife
                }, "Focus session complete. Time for a stretch.");
            }
            else
            {
                model.ShowStatus("Focus session complete.");
            }
        }
        model.ShowFocus(focus);
    }

    private void RefreshCare()
    {
        if (Settings.Name.Length == 0)
        {
            return;
        }
        CareState state = Care.Advance(Settings.Care, DateTimeOffset.UtcNow);
        Mood mood = Care.GetMood(state);
        if (mood != lastMood)
        {
            lastMood = mood;
            model.ShowCare(state, Care.Describe(state));
            if (!IsQuiet && !focus.IsRunning && DateTimeOffset.UtcNow >= toyUntil && !this.companion.HasTarget)
            {
                Companion companion = this.companion;
                Activity reaction;
                switch (mood)
                {
                case Mood.Sleepy:
                    reaction = Activity.Yawn;
                    break;
                case Mood.Bored:
                    reaction = Activity.Nudge;
                    break;
                case Mood.Hungry:
                case Mood.Thirsty:
                    reaction = Activity.Eat;
                    break;
                default:
                    reaction = Activity.Greet;
                    break;
                }
                companion.React(reaction);
            }
        }
        else
        {
            model.ShowCare(state);
        }
    }

    private void RefreshMonitors()
    {
        DesktopMonitor[] array = (from monitor in DesktopWindows.GetMonitors()
            where Habitat.IsUsable(monitor.WorkArea)
            select monitor).ToArray();
        if (array.SequenceEqual(Monitors))
        {
            return;
        }
        Monitors = array;
        failedOverlay = false;
        Dashboard.UpdateMonitors();
        HabitatEditor? habitatEditor = editor;
        if (habitatEditor != null && habitatEditor.IsVisible)
        {
            DesktopMonitor? desktopMonitor = editingMonitor;
            if (desktopMonitor is not null && !((ReadOnlySpan<DesktopMonitor>)array).Contains(desktopMonitor))
            {
                habitatEditor.DialogResult = false;
                model.ShowStatus("The display changed. Open the habitat editor again to use the new work area.");
            }
        }
    }

    private PixelRect ResolveRegion(DesktopMonitor monitor)
    {
        if (monitor.Device == Settings.Monitor)
        {
            PixelRect? region = Settings.Region;
            if (region.HasValue)
            {
                return region.GetValueOrDefault().FitInside(monitor.WorkArea);
            }
        }
        return Habitat.Preset(monitor.WorkArea, HabitatCorner.BottomRight);
    }

    public void SetPreset(DesktopMonitor monitor, HabitatCorner corner)
    {
        string device = monitor.Device;
        RefreshMonitors();
        DesktopMonitor? desktopMonitor = Monitors.FirstOrDefault((DesktopMonitor item) => item.Device == device);
        if (desktopMonitor is not null)
        {
            Apply(Settings with
            {
                Monitor = device,
                Region = Habitat.Preset(desktopMonitor.WorkArea, corner)
            }, "Your corner habitat is ready.");
        }
        else
        {
            model.ShowStatus("That display is unavailable. Choose a connected display.");
        }
    }

    public void EditHabitat(DesktopMonitor? chosen)
    {
        if (editor != null)
        {
            return;
        }
        RefreshMonitors();
        DesktopMonitor? monitor = Monitors.FirstOrDefault((DesktopMonitor item) => item.Device == chosen?.Device) ?? ActiveMonitor;
        if (monitor is null)
        {
            Open();
            model.ShowStatus("No display has enough space for a habitat.");
            return;
        }
        bool isVisible = Dashboard.IsVisible;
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
                DesktopMonitor? desktopMonitor = Monitors.FirstOrDefault((DesktopMonitor item) => item.Device == monitor.Device);
                if (desktopMonitor is not null)
                {
                    Apply(Settings with
                    {
                        Monitor = desktopMonitor.Device,
                        Region = editor.Region.FitInside(desktopMonitor.WorkArea)
                    }, "Your custom habitat is ready.");
                }
                else
                {
                    model.ShowStatus("That display was disconnected before the habitat could be saved.");
                }
            }
        }
        finally
        {
            editor = null;
            editingMonitor = null;
            if (isVisible && !Exiting)
            {
                Open();
            }
        }
    }

    private void Render(object? sender, EventArgs e)
    {
        long endingTimestamp = Stopwatch.GetTimestamp();
        TimeSpan elapsedTime = Stopwatch.GetElapsedTime(timestamp, endingTimestamp);
        timestamp = endingTimestamp;
        Dashboard.PreviewTick(elapsedTime);
        RefreshFocus();
        if (Stopwatch.GetElapsedTime(careTimestamp, endingTimestamp) >= TimeSpan.FromSeconds(15L))
        {
            careTimestamp = endingTimestamp;
            RefreshCare();
            CheckReminders(DateTimeOffset.Now);
            CheckSurprises(DateTimeOffset.UtcNow);
        }
        DesktopMonitor? activeMonitor;
        int num;
        if (editor == null && !foregroundFullscreen)
        {
            AppPetRule? appPetRule = activeRule;
            if ((appPetRule is null || appPetRule.Mode != AppPetMode.Hide) && !Settings.Hidden && Settings.Name.Length != 0 && (!IsQuiet || !Settings.QuietHide) && !failedOverlay)
            {
                activeMonitor = ActiveMonitor;
                if (activeMonitor is not null)
                {
                    if (!Settings.ReducedMotion && !IsQuiet)
                    {
                        AppPetRule? appPetRule2 = activeRule;
                        if (appPetRule2 is null || appPetRule2.Mode != AppPetMode.Still)
                        {
                            num = ((focus.IsRunning && companion.Activity != Activity.Walk) ? 1 : 0);
                            goto IL_0169;
                        }
                    }
                    num = 1;
                    goto IL_0169;
                }
            }
        }
        if (overlay.IsVisible)
        {
            overlay.Hide();
        }
        if (furnitureOverlay.IsVisible)
        {
            furnitureOverlay.Hide();
        }
        HideLifeOverlays();
        SetTickInterval(250);
        return;
        IL_0169:
        bool flag = (byte)num != 0;
        try
        {
            AppPetRule? appPetRule3 = activeRule;
            SavedHabitat? alternate = ((appPetRule3 is not null && appPetRule3.Mode == AppPetMode.Habitat) ? Settings.Habitats.FirstOrDefault((SavedHabitat item) => item.Name.Equals(appPetRule3.Habitat, StringComparison.OrdinalIgnoreCase)) : null);
            DesktopMonitor? desktopMonitor = ((alternate is null) ? activeMonitor : Monitors.FirstOrDefault((DesktopMonitor display) => display.Device == alternate.Monitor));
            RenderCompanions((alternate is not null && desktopMonitor is not null) ? alternate.Region.FitInside(desktopMonitor.WorkArea) : ResolveRegion(activeMonitor), elapsedTime, flag, DateTimeOffset.UtcNow, alternate?.Items ?? Settings.Room);
            if (focus.IsRunning && companion.Arrived)
            {
                companion.Rest();
            }
            SetTickInterval(flag ? 250 : (battery ? 180 : ((companion.Activity == Activity.Walk || second.Activity == Activity.Walk) ? 33 : 100)));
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
        TimeSpan timeSpan = TimeSpan.FromMilliseconds(milliseconds);
        if (tick.Interval != timeSpan)
        {
            tick.Interval = timeSpan;
        }
    }

    private void Exit()
    {
        if (Settings.Name.Length != 0)
        {
            Apply(Settings with
            {
                Care = Care.Advance(Settings.Care, DateTimeOffset.UtcNow)
            }, "Companion saved.");
        }
        Exiting = true;
        application.Shutdown();
    }

    public void Dispose()
    {
        DisposeShortcuts();
        tick.Stop();
        monitorTick.Stop();
        tray.Visible = false;
        tray.ContextMenuStrip?.Dispose();
        tray.Dispose();
        player?.Dispose();
        wave?.Dispose();
        Icon.Dispose();
    }

    public void OpenLifeSettings()
    {
        CompanionSettings companionSettings = new CompanionSettings(this);
        companionSettings.Owner = Dashboard;
        companionSettings.Icon = Dashboard.Icon;
        companionSettings.ShowDialog();
    }

    public Preferences ForAdoption(Species species, string name, DateTimeOffset now)
    {
        if (species == Settings.Species && Settings.Name.Length != 0)
        {
            return Settings with
            {
                Name = name,
                Care = Care.Advance(Settings.Care, now)
            };
        }
        PetProfile? otherPet = Settings.OtherPet;
        PetProfile? obj = ((otherPet is not null && otherPet.Species == species) ? Settings.OtherPet : null);
        PetProfile? otherPet2 = ((Settings.Name.Length == 0) ? null : PetProfile.From(Settings with
        {
            Care = Care.Advance(Settings.Care, now)
        }));
        Preferences preferences = obj?.ApplyTo(Settings) ?? Settings with
        {
            Species = species,
            Coat = Coat.Original,
            Greeting = "",
            Life = new CompanionLife(),
            Care = new CareState
            {
                UpdatedAt = now,
                AdoptedAt = now
            }
        };
        return preferences with
        {
            Name = name,
            OtherPet = otherPet2,
            Care = (Settings.GentleCare ? preferences.Care with
            {
                UpdatedAt = now
            } : preferences.Care)
        };
    }

    public void SwitchCompanion()
    {
        PetProfile? otherPet = Settings.OtherPet;
        if (otherPet is not null)
        {
            Apply(ForAdoption(otherPet.Species, otherPet.Name, DateTimeOffset.UtcNow), otherPet.Name + " is now your active companion.", resetCompanion: true);
        }
    }

    public void SaveHabitat(string name)
    {
        DesktopMonitor? activeMonitor = ActiveMonitor;
        if (activeMonitor is null || !TextRules.IsValid(name, 24) || name.Length == 0)
        {
            model.ShowStatus("Choose a display and enter a habitat name.");
            return;
        }
        SavedHabitat[] array = Settings.Habitats.Where((SavedHabitat item) => !item.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (array.Length != 8)
        {
            var habitat = new SavedHabitat(name, activeMonitor.Device, ResolveRegion(activeMonitor), Settings.Room);
            Apply(Settings with { Habitats = [.. array, habitat] }, "Habitat saved.");
        }
    }

    public void LoadHabitat(SavedHabitat item)
    {
        Apply(Settings with
        {
            Monitor = item.Monitor,
            Region = item.Region,
            Room = item.Items
        }, "Using " + item.Name + ".", resetCompanion: true);
    }

    public void ExportBackup(string path)
    {
        store.Export(path, Settings with
        {
            Care = ((Settings.Name.Length == 0) ? Settings.Care : Care.Advance(Settings.Care, DateTimeOffset.UtcNow))
        });
    }

    public Preferences ReadBackup(string path)
    {
        return store.Import(path);
    }

    private void CheckReminders(DateTimeOffset now)
    {
        DateOnly dateOnly = DateOnly.FromDateTime(now.DateTime);
        if (reminderDay != dateOnly)
        {
            delivered.Clear();
            reminderDay = dateOnly;
        }
        if (Settings.Name.Length == 0 || IsQuiet || focus.IsRunning)
        {
            return;
        }
        int minute = now.Hour * 60 + now.Minute;
        foreach (Reminder item in Settings.Reminders.Where((Reminder item) => item.Minute == minute))
        {
            if (delivered.Add(item))
            {
                string text = Settings.Name + " · " + item.Activity;
                if (Settings.ReminderBubble && overlay.IsVisible)
                {
                    overlay.Say(item.Activity);
                }
                else
                {
                    tray.ShowBalloonTip(3500, "PawPal reminder", text, ToolTipIcon.None);
                }
                model.ShowStatus(text);
            }
        }
    }

    public void StartToy(int? target = null, bool reportUnavailable = false)
    {
        if (Settings.Name.Length == 0 || Settings.Hidden || editor != null || IsQuiet || focus.IsRunning)
        {
            if (reportUnavailable)
                model.ShowStatus("Show your pet and end any quiet or focus session to throw a toy.");
            return;
        }
        DesktopMonitor? activeMonitor = ActiveMonitor;
        if (activeMonitor is null)
        {
            if (reportUnavailable)
                model.ShowStatus("Choose a connected display in Habitat first.");
            return;
        }
        DateTimeOffset utcNow = DateTimeOffset.UtcNow;
        if (utcNow < toyUntil)
        {
            if (reportUnavailable)
                model.ShowStatus("Your pet is still chasing the toy.");
            return;
        }
        var (careState, text) = Care.Interact(Settings.Care, CareAction.Play, utcNow);
        if (careState.Journal == Settings.Care.Journal)
        {
            model.ShowStatus(text);
            model.ShowCare(careState, text);
            return;
        }
        CompanionLife companionLife = Settings.Life with
        {
            ToyPlays = Math.Min(9999, Settings.Life.ToyPlays + 1)
        };
        if (companionLife.ToyPlays == 1)
        {
            companionLife = CompanionRoutines.Remember(companionLife, utcNow, (Settings.Species == Species.Dog) ? "First fetch" : "First feather chase");
        }
        if (companionLife.ToyPlays == 3)
        {
            companionLife = CompanionRoutines.Remember(companionLife, utcNow, "Bandana unlocked");
        }
        Preferences preferences = Settings with
        {
            Care = careState,
            Life = companionLife
        };
        Apply(preferences, (Settings.Species == Species.Dog) ? "Fetch the ball!" : "Catch the feather!");
        if (!(Settings != preferences))
        {
            PixelRect pixelRect = ResolveRegion(activeMonitor);
            bool flag = Settings.SharedHabitat && Settings.OtherPet is not null;
            if (flag)
            {
                pixelRect = pixelRect with
                {
                    Width = pixelRect.Width / 2
                };
            }
            int num = ((Settings.Room.Length != 0 || flag) ? pixelRect.Right : (HabitatInventory.PlaceItem(pixelRect, Settings.Furniture)?.X ?? pixelRect.Right));
            toyX = Math.Clamp(target ?? (pixelRect.X + pixelRect.Width * 2 / 3), pixelRect.X + 8, num - 8);
            toyUntil = utcNow.AddSeconds(Settings.Life.Playroom.Style switch
            {
                PlayStyle.Tease => 8,
                PlayStyle.ShortBursts => 4,
                _ => 6,
            });
            secondToyTurn = false;
            roomTarget = null;
            secondRoomTarget = null;
            pairRestPending = flag;
            if (Settings.ReducedMotion)
            {
                companion.React(Activity.Trick);
            }
            else
            {
                companion.Chase(toyX);
            }
            if (flag)
            {
                second.React(Activity.Nudge);
            }
            PlaySound(Settings.Species, 0);
        }
    }

    private void RenderCompanions(PixelRect region, TimeSpan elapsed, bool reduced, DateTimeOffset now, RoomItem[] room)
    {
        PetProfile? petProfile = (Settings.SharedHabitat ? Settings.OtherPet : null);
        bool flag = petProfile is null && now < visitorUntil;
        if (flag)
        {
            petProfile = new PetProfile((Settings.Species == Species.Cat) ? Species.Dog : Species.Cat, "Neighbor", Coat.Silver, "", new CareState(), new CompanionLife());
        }
        int num = Settings.SpriteScale;
        PixelRect pixelRect = region;
        PixelRect pixelRect2 = region;
        if (petProfile is not null)
        {
            int num2 = region.Width / 2;
            num = Math.Min(num, Math.Max(1, num2 / 48));
            pixelRect = region with
            {
                Width = num2
            };
            pixelRect2 = new PixelRect(region.X + num2, region.Y, region.Width - num2, region.Height);
        }
        if (!reduced)
        {
            NavigateHome(room, region, pixelRect, this.companion, Settings.Care, now, ref roomTarget, ref nextHomeVisit);
        }
        Companion companion = this.companion;
        PixelRect region2 = pixelRect;
        int scale = num;
        TimeSpan elapsed2 = elapsed;
        bool reducedMotion = reduced;
        HabitatItem furniture = ((room.Length == 0 && petProfile is null) ? Settings.Furniture : HabitatItem.None);
        double speed = ((!(now < toyUntil)) ? 1.0 : (Settings.Life.Playroom.Style switch
        {
            PlayStyle.Tease => 0.62,
            PlayStyle.ShortBursts => 1.65,
            _ => 1.15,
        }));
        PixelRect pixelRect3 = companion.Step(region2, scale, elapsed2, reducedMotion, furniture, speed);
        if (this.companion.Arrived)
        {
            RoomItem? roomItem = roomTarget;
            if (roomItem is not null)
            {
                roomTarget = null;
                CareState careState = VisitHome(roomItem, this.companion, Settings.Care, now, primary: true);
                if (careState != Settings.Care)
                {
                    Apply(Settings with
                    {
                        Care = careState
                    }, Settings.Name + " used the habitat bowl.");
                }
            }
        }
        if (petProfile is not null)
        {
            if (!reduced && !flag)
            {
                NavigateHome(room, region, pixelRect2, second, petProfile.Care, now, ref secondRoomTarget, ref nextSecondHomeVisit);
            }
            if (pairRestPending && now >= toyUntil)
            {
                pairRestPending = false;
                second.Rest();
                this.companion.Rest();
            }
            PixelRect bounds = second.Step(pixelRect2, num, elapsed, reduced);
            if (secondToyTurn && second.Arrived)
            {
                toyUntil = now.AddMilliseconds(450.0);
            }
            if (second.Arrived)
            {
                RoomItem? roomItem2 = secondRoomTarget;
                if (roomItem2 is not null)
                {
                    secondRoomTarget = null;
                    CareState careState2 = VisitHome(roomItem2, second, petProfile.Care, now, primary: false);
                    if (careState2 != petProfile.Care && !flag)
                    {
                        Apply(Settings with
                        {
                            OtherPet = petProfile with
                            {
                                Care = careState2
                            }
                        }, petProfile.Name + " used the habitat bowl.");
                    }
                }
            }
            if (now < secondBurrowUntil)
            {
                HideIfVisible(otherOverlay);
            }
            else
            {
                otherOverlay.Render(petProfile.ApplyTo(Settings), bounds, second.Activity, secondAnimation.Advance(second.Activity, elapsed, reduced), second.FacingLeft);
            }
        }
        else
        {
            HideIfVisible(otherOverlay);
        }
        if (room.Length == 0)
        {
            PixelRect? pixelRect4 = HabitatInventory.PlaceItem(region, Settings.Furniture);
            if (pixelRect4.HasValue)
            {
                PixelRect valueOrDefault = pixelRect4.GetValueOrDefault();
                furnitureOverlay.RenderFurniture(valueOrDefault, Settings.Furniture, Settings.AlwaysOnTop, style: Settings.PetStyle);
                goto IL_0417;
            }
        }
        HideIfVisible(furnitureOverlay);
        goto IL_0417;
        IL_0417:
        for (int i = 0; i < roomOverlays.Length; i++)
        {
            if (i >= room.Length)
            {
                HideIfVisible(roomOverlays[i]);
                continue;
            }
            RoomItem roomItem3 = room[i];
            PixelRect bounds2 = CompanionRoutines.PlaceRoomItem(region, roomItem3);
            roomOverlays[i].RenderFurniture(bounds2, roomItem3.Item, Settings.AlwaysOnTop, roomItem3.Color, Settings.PetStyle);
            if (reduced || this.companion.HasTarget || focus.IsRunning || !(now >= roomReactionAt) || !(now >= toyUntil) || Math.Abs(pixelRect3.X + pixelRect3.Width / 2 - bounds2.X - bounds2.Width / 2) > 23 || Math.Abs(pixelRect3.Bottom - bounds2.Bottom) > 25)
            {
                continue;
            }
            roomReactionAt = now.AddSeconds(8.0);
            furniture = roomItem3.Item;
            if ((furniture == HabitatItem.Cushion || furniture == HabitatItem.DogBed) ? true : false)
            {
                this.companion.Rest();
                continue;
            }
            furniture = roomItem3.Item;
            if ((uint)(furniture - 6) <= 1u)
            {
                platformUntil = now.AddSeconds(3.0);
                platformLift = ((roomItem3.Item == HabitatItem.Shelf) ? 28 : 15);
                this.companion.React(Activity.Trick);
                continue;
            }
            furniture = roomItem3.Item;
            if ((uint)(furniture - 8) <= 1u)
            {
                burrowUntil = now.AddSeconds(4.0);
                burrowKind = roomItem3.Item;
                this.companion.Rest();
            }
            else if (roomItem3.Item == HabitatItem.Door && now >= doorCooldown && Settings.Habitats.Length >= 2 && activeRule is null)
            {
                SavedHabitat? savedHabitat = Settings.Habitats.FirstOrDefault(delegate(SavedHabitat saved)
                {
                    if (!(saved.Monitor != Settings.Monitor))
                    {
                        PixelRect region3 = saved.Region;
                        PixelRect? region4 = Settings.Region;
                        return region3 != region4;
                    }
                    return true;
                });
                if (savedHabitat is not null)
                {
                    doorCooldown = now.AddMinutes(2.0);
                    LoadHabitat(savedHabitat);
                    return;
                }
            }
            else
            {
                furniture = roomItem3.Item;
                if ((uint)(furniture - 2) <= 1u)
                {
                    this.companion.React((roomItem3.Item == HabitatItem.ToyBasket) ? Activity.Nudge : Activity.Trick);
                }
            }
        }
        if (now < toyUntil)
        {
            if (this.companion.Arrived)
            {
                if (petProfile is not null && !secondToyTurn)
                {
                    secondToyTurn = true;
                    toyX = pixelRect2.X + pixelRect2.Width / 2;
                    toyUntil = now.AddSeconds(5.0);
                    second.Chase(toyX);
                }
                else
                {
                    toyUntil = now.AddMilliseconds(450.0);
                }
            }
            PixelRect pixelRect5 = ((secondToyTurn && petProfile is not null) ? pixelRect2 : pixelRect);
            int num3 = Math.Clamp(toyX, pixelRect5.X + 8, pixelRect5.Right - 8);
            ToyDesign toy = Settings.Life.Playroom.Toy;
            double totalSeconds = (toyUntil - now).TotalSeconds;
            scale = ((!reduced) ? (toy.Motion switch
            {
                ToyMotion.Bounce => (int)(Math.Abs(Math.Sin(totalSeconds * 9.0)) * 25.0),
                ToyMotion.Flutter => (int)((1.0 + Math.Sin(totalSeconds * 7.0)) * 12.0),
                _ => 0,
            }) : 0);
            int num4 = scale;
            int y = pixelRect5.Bottom - 18 - num4;
            toyOverlay.RenderToy(new PixelRect(num3 - 8, y, 16, 16), (secondToyTurn && petProfile is not null) ? petProfile.Species : Settings.Species, Settings.AlwaysOnTop, toy);
        }
        else
        {
            HideIfVisible(toyOverlay);
        }
        if (now < platformUntil)
        {
            pixelRect3 = pixelRect3 with
            {
                Y = Math.Max(pixelRect.Y, pixelRect3.Y - platformLift)
            };
        }
        reducedMotion = now < burrowUntil;
        if (reducedMotion)
        {
            furniture = burrowKind;
            bool flag2 = (uint)(furniture - 8) <= 1u;
            reducedMotion = flag2;
        }
        if (reducedMotion && (burrowUntil - now).TotalSeconds > 0.8)
        {
            HideIfVisible(overlay);
        }
        else
        {
            overlay.Render(Settings, pixelRect3, this.companion.Activity, animation.Advance(this.companion.Activity, elapsed, reduced), this.companion.FacingLeft, now < burrowUntil && burrowKind == HabitatItem.Blanket);
        }
    }

    private void HideLifeOverlays()
    {
        HideIfVisible(otherOverlay);
        HideIfVisible(toyOverlay);
        Overlay[] array = roomOverlays;
        for (int i = 0; i < array.Length; i++)
        {
            HideIfVisible(array[i]);
        }
    }

    private static void HideIfVisible(Overlay window)
    {
        if (window.IsVisible)
        {
            window.Hide();
        }
    }

    private void PlaySound(Species species, int tone)
    {
        bool flag = !Settings.Sounds || Settings.Volume == 0 || IsQuiet || focus.IsRunning || foregroundFullscreen;
        if (!flag)
        {
            bool flag2;
            switch (activeRule?.Mode)
            {
            case AppPetMode.Hide:
            case AppPetMode.Mute:
                flag2 = true;
                break;
            default:
                flag2 = false;
                break;
            }
            flag = flag2;
        }
        if (flag)
        {
            return;
        }
        player?.Stop();
        player?.Dispose();
        wave?.Dispose();
        wave = new MemoryStream();
        using (BinaryWriter binaryWriter = new BinaryWriter(wave, Encoding.ASCII, leaveOpen: true))
        {
            binaryWriter.Write("RIFF"u8);
            binaryWriter.Write(4836);
            binaryWriter.Write("WAVEfmt "u8);
            binaryWriter.Write(16);
            binaryWriter.Write((short)1);
            binaryWriter.Write((short)1);
            binaryWriter.Write(16000);
            binaryWriter.Write(32000);
            binaryWriter.Write((short)2);
            binaryWriter.Write((short)16);
            binaryWriter.Write("data"u8);
            binaryWriter.Write(4800);
            for (int i = 0; i < 2400; i++)
            {
                double num = (double)i / 2400.0;
                double num2 = ((species == Species.Cat) ? 420 : 195) + tone * 40;
                double num3 = Math.Sin((double)i * num2 * 2.0 * Math.PI / 16000.0) * Math.Sin(num * Math.PI);
                binaryWriter.Write((short)(num3 * (double)Settings.Volume * 45.0));
            }
        }
        wave.Position = 0L;
        player = new SoundPlayer(wave);
        try
        {
            player.Play();
        }
        catch (InvalidOperationException)
        {
        }
    }

    public void SetStartup(bool enabled, bool trayOnly)
    {
        if (!enabled)
        {
            using var existing = Registry.CurrentUser.OpenSubKey(StartupRegistry, writable: true);
            existing?.DeleteValue("PawPal", throwOnMissingValue: false);
            return;
        }

        string executable = Environment.ProcessPath ?? throw new InvalidOperationException("PawPal executable path is unavailable.");
        string command = $"\"{executable}\"";
        if (trayOnly)
            command += " --tray";
        if (customDataDirectory is { } path)
        {
            // A backslash before a closing quote must be escaped in a Windows command line.
            string argument = path.EndsWith('\\') ? path + "\\" : path;
            command += $" --data-dir \"{argument}\"";
        }

        using var key = Registry.CurrentUser.CreateSubKey(StartupRegistry);
        key.SetValue("PawPal", command);
    }

    private void UpdateDesktopAutomation()
    {
        bool flag = Settings.Automation.FullscreenPause || Settings.Automation.Rules.Length != 0;
        (string, bool) active = (flag ? DesktopWindows.Foreground() : ("", false));
        activeRule = Settings.Automation.Rules.FirstOrDefault((AppPetRule rule) => rule.Process.Equals(active.Item1, StringComparison.OrdinalIgnoreCase));
        foregroundFullscreen = active.Item2 && Settings.Automation.FullscreenPause;
        battery = Settings.Automation.BatterySaver && SystemInformation.PowerStatus.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Offline;
    }

    public void UpdateShortcuts()
    {
        if (!Settings.Automation.GlobalShortcuts)
        {
            DisposeShortcuts();
        }
        else if (shortcuts == null)
        {
            shortcuts = new HwndSource(new HwndSourceParameters("PawPal shortcuts")
            {
                ParentWindow = new IntPtr(-3)
            });
            shortcuts.AddHook(ShortcutMessage);
            bool num = DesktopWindows.RegisterShortcut(shortcuts.Handle, 1, 80u);
            bool flag = DesktopWindows.RegisterShortcut(shortcuts.Handle, 2, 79u);
            bool flag2 = DesktopWindows.RegisterShortcut(shortcuts.Handle, 3, 73u);
            if (!num || !flag || !flag2)
            {
                model.ShowStatus("Some PawPal shortcuts are already in use.");
            }
        }
    }

    private nint ShortcutMessage(nint hwnd, int message, nint id, nint parameter, ref bool handled)
    {
        if (message != 786)
        {
            return 0;
        }
        switch ((int)id)
        {
        case 1:
            ToggleVisibility();
            break;
        case 2:
            Open();
            break;
        case 3:
            Apply(Settings with
            {
                ClickThrough = !Settings.ClickThrough
            }, "Click-through changed.");
            break;
        default:
            return 0;
        }
        handled = true;
        return 0;
    }

    private void DisposeShortcuts()
    {
        if (shortcuts != null)
        {
            for (int i = 1; i <= 3; i++)
            {
                DesktopWindows.UnregisterShortcut(shortcuts.Handle, i);
            }
            shortcuts.Dispose();
            shortcuts = null;
        }
    }

    public void OpenPlayroom(bool desktopSettings = false)
    {
        if (!Dashboard.IsVisible)
        {
            Open();
        }
        PlayroomWindow playroomWindow = new PlayroomWindow(this, desktopSettings);
        playroomWindow.Owner = Dashboard;
        playroomWindow.Icon = Dashboard.Icon;
        playroomWindow.ShowDialog();
    }

    public void Respond(Activity action, string message)
    {
        if (Settings.Name.Length != 0)
        {
            model.ShowStatus(message);
            if (!focus.IsRunning && !IsQuiet)
            {
                companion.React(action);
            }
        }
    }

    public void PetStroke()
    {
        Respond(Activity.Greet, (Settings.Species == Species.Cat) ? (Settings.Name + " leans into the stroke.") : (Settings.Name + " tilts their head."));
    }

    public void PutOnBlanket()
    {
        if (Settings.Name.Length != 0 && Settings.Room.Any(delegate(RoomItem item)
        {
            HabitatItem item2 = item.Item;
            return (item2 == HabitatItem.DogBed || item2 == HabitatItem.Blanket) ? true : false;
        }))
        {
            burrowKind = HabitatItem.Blanket;
            burrowUntil = DateTimeOffset.UtcNow.AddSeconds(12.0);
            companion.Rest();
            model.ShowStatus(Settings.Name + " is tucked under the blanket.");
        }
    }

    public void RecallPet()
    {
        DesktopMonitor? activeMonitor = ActiveMonitor;
        if (activeMonitor is not null && !Settings.ReducedMotion && !IsQuiet)
        {
            PixelRect pixelRect = ResolveRegion(activeMonitor);
            companion.Chase(pixelRect.X + pixelRect.Width / 4);
        }
    }

    public void SaveProgress(PlayroomProgress progress, string message)
    {
        Apply(Settings with
        {
            Life = Settings.Life with
            {
                Playroom = progress
            }
        }, message);
    }

    private void CheckSurprises(DateTimeOffset now)
    {
        bool flag = now < nextSurprise || Settings.Name.Length == 0 || Settings.Hidden || IsQuiet || focus.IsRunning || foregroundFullscreen;
        bool flag2;
        if (!flag)
        {
            AppPetMode? appPetMode = activeRule?.Mode;
            if (appPetMode.HasValue)
            {
                AppPetMode valueOrDefault = appPetMode.GetValueOrDefault();
                if ((uint)valueOrDefault <= 1u)
                {
                    flag2 = true;
                    goto IL_0092;
                }
            }
            flag2 = false;
            goto IL_0092;
        }
        goto IL_0096;
        IL_0092:
        flag = flag2;
        goto IL_0096;
        IL_0096:
        if (!flag)
        {
            nextSurprise = now.AddMinutes(18.0);
            DateOnly dateOnly = DateOnly.FromDateTime(now.LocalDateTime);
            PlayroomProgress playroom = Settings.Life.Playroom;
            PlayroomProgress playroomProgress = PlayroomActivities.Deliver(playroom, dateOnly);
            if (playroomProgress != playroom)
            {
                SaveProgress(playroomProgress, Settings.Name + " brought you a " + playroomProgress.Treasures[^1].ToLowerInvariant() + ".");
                overlay.Say(playroomProgress.Treasures[^1]);
                companion.React(Activity.Greet);
            }
            else if (dateOnly.DayNumber % 3 == 0 && !Settings.SharedHabitat && ActiveMonitor is not null)
            {
                visitorUntil = now.AddSeconds(10.0);
                second.React(Activity.Greet);
                overlay.Say("A neighbor came to visit");
            }
            else
            {
                companion.React((Settings.Species == Species.Cat) ? Activity.Groom : Activity.Dream);
            }
            DatedLetter? letter = playroomProgress.Letter;
            if (letter is not null && dateOnly >= letter.OpensOn)
            {
                overlay.Say("Your letter is ready in the Playroom");
            }
        }
    }

    public void KeyboardToy(int position)
    {
        DesktopMonitor? activeMonitor = ActiveMonitor;
        if (activeMonitor is not null)
        {
            PixelRect pixelRect = ResolveRegion(activeMonitor);
            StartToy(pixelRect.X + pixelRect.Width * Math.Clamp(position, 0, 100) / 100);
        }
    }

    public void OpenRoomEditor(Window? owner = null)
    {
        if (ActiveMonitor is null)
        {
            model.ShowStatus("Choose a display before arranging a room.");
            return;
        }
        RoomEditor roomEditor = new RoomEditor(Settings.Room)
        {
            Owner = (owner ?? Dashboard),
            Icon = Dashboard.Icon
        };
        if (roomEditor.ShowDialog() == true)
        {
            Apply(Settings with
            {
                Room = roomEditor.Items
            }, "Interactive habitat saved.", resetCompanion: true);
        }
    }

    private RoomItem? ChooseHomeTarget(RoomItem[] items, PixelRect full, PixelRect available, CareState care)
    {
        RoomItem[] source = items.Where((RoomItem item) => available.Contains(CompanionRoutines.PlaceRoomItem(full, item))).ToArray();
        HabitatItem first = ((care.Hydration < 65.0) ? HabitatItem.WaterBowl : ((care.Fullness < 55.0) ? HabitatItem.FoodBowl : ((care.Energy < 55.0) ? HabitatItem.DogBed : HabitatItem.ToyBasket)));
        return source.FirstOrDefault((RoomItem item) => item.Item == first) ?? source.FirstOrDefault((RoomItem item) => (first == HabitatItem.WaterBowl && item.Item == HabitatItem.FoodBowl && care.Fullness < 55.0) || (first == HabitatItem.DogBed && item.Item == HabitatItem.Cushion)) ?? (from _ in source.Where(delegate(RoomItem item)
            {
                switch (item.Item)
                {
                case HabitatItem.Cushion:
                case HabitatItem.ToyBasket:
                case HabitatItem.DogBed:
                case HabitatItem.Ramp:
                case HabitatItem.Shelf:
                case HabitatItem.Hideout:
                case HabitatItem.Tunnel:
                case HabitatItem.CardboardBox:
                    return true;
                default:
                    return false;
                }
            })
            orderby Random.Shared.Next()
            select _).FirstOrDefault();
    }

    private void NavigateHome(RoomItem[] items, PixelRect full, PixelRect available, Companion pet, CareState care, DateTimeOffset now, ref RoomItem? target, ref DateTimeOffset next)
    {
        if (target is not null && !pet.HasTarget)
        {
            target = null;
        }
        if (!(now < next) && !pet.HasTarget && !(now < toyUntil) && !focus.IsRunning && !IsQuiet)
        {
            next = now.AddSeconds(26.0);
            target = ChooseHomeTarget(items, full, available, Care.Advance(care, now));
            if (target is not null)
            {
                PixelRect pixelRect = CompanionRoutines.PlaceRoomItem(full, target);
                pet.Chase(pixelRect.X + pixelRect.Width / 2, pixelRect.Bottom);
            }
        }
    }

    private CareState VisitHome(RoomItem item, Companion pet, CareState care, DateTimeOffset now, bool primary)
    {
        switch (item.Item)
        {
        case HabitatItem.FoodBowl:
            pet.React(Activity.Eat);
            vent(primary, "Found the food bowl");
            return Care.Advance(care, now)with
            {
                Fullness = 100.0
            };
        case HabitatItem.WaterBowl:
            pet.React(Activity.Eat);
            vent(primary, "Having a drink");
            return Care.Advance(care, now)with
            {
                Hydration = 100.0
            };
        case HabitatItem.Cushion:
        case HabitatItem.DogBed:
            pet.Rest();
            break;
        case HabitatItem.Hideout:
        case HabitatItem.Tunnel:
        case HabitatItem.CardboardBox:
            pet.Rest();
            if (primary)
            {
                burrowKind = HabitatItem.Hideout;
                burrowUntil = now.AddSeconds(4.0);
            }
            else
            {
                secondBurrowUntil = now.AddSeconds(4.0);
            }
            break;
        case HabitatItem.ToyBasket:
            pet.React(Activity.Nudge);
            break;
        default:
            pet.React(Activity.Trick);
            break;
        }
        return care;
        void vent(bool isPrimary, string text)
        {
            if (isPrimary)
            {
                overlay.Say(text);
            }
            else
            {
                otherOverlay.Say(text);
            }
        }
    }

    public RoomBlueprint? MakeBlueprint(string name)
    {
        DesktopMonitor? activeMonitor = ActiveMonitor;
        if (activeMonitor is null)
        {
            return null;
        }
        return new RoomBlueprint(name, ResolveRegion(activeMonitor).Width, ResolveRegion(activeMonitor).Height, Settings.Room);
    }

    public void UseBlueprint(RoomBlueprint blueprint)
    {
        DesktopMonitor? activeMonitor = ActiveMonitor;
        if (activeMonitor is not null)
        {
            PixelRect pixelRect = ResolveRegion(activeMonitor);
            PixelRect pixelRect2 = new PixelRect(pixelRect.X, pixelRect.Y, blueprint.Width, blueprint.Height);
            Apply(Settings with
            {
                Monitor = activeMonitor.Device,
                Region = pixelRect2.FitInside(activeMonitor.WorkArea),
                Room = blueprint.Items
            }, "Using " + blueprint.Name + ".", resetCompanion: true);
        }
    }
}
