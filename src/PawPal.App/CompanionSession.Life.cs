// SPDX-License-Identifier: Apache-2.0
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Media;
using System.Windows;
using PawPal.Core;
using PawPal.Engine;

namespace PawPal;

internal sealed partial class CompanionSession
{
    private Overlay otherOverlay = null!;
    private Overlay toyOverlay = null!;
    private Overlay[] roomOverlays = [];
    private readonly Companion second = new(Random.Shared);
    private readonly SpriteAnimation secondAnimation = new();
    private readonly HashSet<Reminder> delivered = [];
    private DateOnly reminderDay;
    private DateTimeOffset toyUntil;
    private DateTimeOffset roomReactionAt;
    private int toyX;
    private bool pairRestPending;
    private bool secondToyTurn;
    private SoundPlayer? player;
    private MemoryStream? wave;
    private readonly System.Windows.Forms.ToolStripMenuItem savedHabitats = new("Saved habitats");
    private readonly System.Windows.Forms.ToolStripMenuItem switchPet = new("Switch companion");

    public void OpenLifeSettings() => new CompanionSettings(this) { Owner = Dashboard, Icon = Dashboard.Icon }.ShowDialog();

    public Preferences ForAdoption(Species species, string name, DateTimeOffset now)
    {
        if (species == Settings.Species && Settings.Name.Length != 0)
            return Settings with { Name = name, Care = Care.Advance(Settings.Care, now) };
        var incoming = Settings.OtherPet?.Species == species ? Settings.OtherPet : null;
        var outgoing = Settings.Name.Length == 0 ? null : PetProfile.From(Settings with { Care = Care.Advance(Settings.Care, now) });
        var result = incoming?.ApplyTo(Settings) ?? Settings with
        {
            Species = species, Coat = Coat.Original, Greeting = "", Life = new(), Care = new() { UpdatedAt = now, AdoptedAt = now }
        };
        return result with { Name = name, OtherPet = outgoing, Care = Settings.GentleCare ? result.Care with { UpdatedAt = now } : result.Care };
    }

    public void SwitchCompanion()
    {
        if (Settings.OtherPet is not { } other)
            return;
        Apply(ForAdoption(other.Species, other.Name, DateTimeOffset.UtcNow),
            $"{other.Name} is now your active companion.", resetCompanion: true);
    }

    public void SaveHabitat(string name)
    {
        if (ActiveMonitor is not { } monitor || !TextRules.IsValid(name, 24) || name.Length == 0)
        {
            model.ShowStatus("Choose a display and enter a habitat name.");
            return;
        }
        var items = Settings.Habitats.Where(item => !item.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (items.Length == 8)
            return;
        Apply(Settings with { Habitats = [..items, new(name, monitor.Device, ResolveRegion(monitor), Settings.Room)] }, "Habitat saved.");
    }

    public void LoadHabitat(SavedHabitat item) =>
        Apply(Settings with { Monitor = item.Monitor, Region = item.Region, Room = item.Items },
            $"Using {item.Name}.", resetCompanion: true);

    public void ExportBackup(string path) => store.Export(path, Settings with
    {
        Care = Settings.Name.Length == 0 ? Settings.Care : Care.Advance(Settings.Care, DateTimeOffset.UtcNow)
    });

    public Preferences ReadBackup(string path) => store.Import(path);

    private bool IsQuiet => CompanionRoutines.IsQuiet(Settings, DateTimeOffset.Now);

    private void CheckReminders(DateTimeOffset now)
    {
        var day = DateOnly.FromDateTime(now.DateTime);
        if (reminderDay != day)
        {
            delivered.Clear();
            reminderDay = day;
        }
        if (Settings.Name.Length == 0 || IsQuiet || focus.IsRunning)
            return;
        int minute = now.Hour * 60 + now.Minute;
        foreach (var reminder in Settings.Reminders.Where(item => item.Minute == minute))
        {
            if (!delivered.Add(reminder))
                continue;
            string message = $"{Settings.Name} · {reminder.Activity}";
            if (Settings.ReminderBubble && overlay.IsVisible)
                overlay.Say(reminder.Activity);
            else
                tray.ShowBalloonTip(3500, "PawPal reminder", message, System.Windows.Forms.ToolTipIcon.None);
            model.ShowStatus(message);
        }
    }

    public void StartToy(int? target = null)
    {
        if (Settings.Name.Length == 0 || Settings.Hidden || editor is not null || IsQuiet || focus.IsRunning
            || ActiveMonitor is not { } monitor)
            return;
        var now = DateTimeOffset.UtcNow;
        if (now < toyUntil)
            return;
        var (care, reply) = Care.Interact(Settings.Care, CareAction.Play, now);
        if (ReferenceEquals(care.Journal, Settings.Care.Journal))
        {
            model.ShowStatus(reply);
            model.ShowCare(care, reply);
            return;
        }
        var life = Settings.Life with { ToyPlays = Math.Min(9999, Settings.Life.ToyPlays + 1) };
        if (life.ToyPlays == 1)
            life = CompanionRoutines.Remember(life, now, Settings.Species == Species.Dog ? "First fetch" : "First feather chase");
        if (life.ToyPlays == 3)
            life = CompanionRoutines.Remember(life, now, "Bandana unlocked");
        var replacement = Settings with { Care = care, Life = life };
        Apply(replacement, Settings.Species == Species.Dog ? "Fetch the ball!" : "Catch the feather!");
        if (Settings != replacement)
            return;
        var region = ResolveRegion(monitor);
        bool paired = Settings.SharedHabitat && Settings.OtherPet is not null;
        if (paired)
            region = region with { Width = region.Width / 2 };
        int right = Settings.Room.Length == 0 && !paired
            ? HabitatInventory.PlaceItem(region, Settings.Furniture)?.X ?? region.Right : region.Right;
        toyX = Math.Clamp(target ?? region.X + region.Width * 2 / 3, region.X + 8, right - 8);
        toyUntil = now.AddSeconds(6);
        secondToyTurn = false;
        pairRestPending = paired;
        if (Settings.ReducedMotion)
            companion.React(Activity.Trick);
        else
            companion.Chase(toyX);
        if (paired)
            second.React(Activity.Nudge);
        PlaySound(Settings.Species, 0);
    }

    private void RenderCompanions(PixelRect region, TimeSpan elapsed, bool reduced, DateTimeOffset now)
    {
        var other = Settings.SharedHabitat ? Settings.OtherPet : null;
        int scale = Settings.SpriteScale;
        var primary = region;
        var secondary = region;
        if (other is not null)
        {
            int half = region.Width / 2;
            scale = Math.Min(scale, Math.Max(1, half / Habitat.SpriteSize));
            primary = region with { Width = half };
            secondary = new(region.X + half, region.Y, region.Width - half, region.Height);
        }
        var position = companion.Step(primary, scale, elapsed, reduced,
            Settings.Room.Length == 0 && other is null ? Settings.Furniture : HabitatItem.None);
        if (other is not null)
        {
            if (pairRestPending && now >= toyUntil)
            {
                pairRestPending = false;
                second.Rest();
                companion.Rest();
            }
            var otherPosition = second.Step(secondary, scale, elapsed, reduced);
            if (secondToyTurn && second.Arrived)
                toyUntil = now.AddMilliseconds(450);
            otherOverlay.Render(other.ApplyTo(Settings), otherPosition, second.Activity,
                secondAnimation.Advance(second.Activity, elapsed, reduced), second.FacingLeft);
        }
        else
            otherOverlay.Hide();

        if (Settings.Room.Length == 0 && HabitatInventory.PlaceItem(region, Settings.Furniture) is { } item)
            furnitureOverlay.RenderFurniture(item, Settings.Furniture, Settings.AlwaysOnTop);
        else
            furnitureOverlay.Hide();

        for (int i = 0; i < roomOverlays.Length; i++)
        {
            if (i >= Settings.Room.Length)
            {
                roomOverlays[i].Hide();
                continue;
            }
            var furnishing = Settings.Room[i];
            var bounds = CompanionRoutines.PlaceRoomItem(region, furnishing);
            roomOverlays[i].RenderFurniture(bounds, furnishing.Item, Settings.AlwaysOnTop);
            if (!reduced && !focus.IsRunning && now >= roomReactionAt && now >= toyUntil
                && Math.Abs(position.X + position.Width / 2 - bounds.X - bounds.Width / 2) <= 23)
            {
                roomReactionAt = now.AddSeconds(8);
                if (furnishing.Item is HabitatItem.Cushion or HabitatItem.DogBed)
                    companion.Rest();
                else
                    companion.React(furnishing.Item == HabitatItem.ToyBasket ? Activity.Nudge : Activity.Trick);
            }
        }

        if (now < toyUntil)
        {
            if (companion.Arrived)
            {
                if (other is not null && !secondToyTurn)
                {
                    secondToyTurn = true;
                    toyX = secondary.X + secondary.Width / 2;
                    toyUntil = now.AddSeconds(5);
                    second.Chase(toyX);
                }
                else
                    toyUntil = now.AddMilliseconds(450);
            }
            var toyRegion = secondToyTurn && other is not null ? secondary : primary;
            int x = Math.Clamp(toyX, toyRegion.X + 8, toyRegion.Right - 8);
            int y = toyRegion.Bottom - 18;
            toyOverlay.RenderToy(new(x - 8, y, 16, 16), secondToyTurn && other is not null ? other.Species : Settings.Species, Settings.AlwaysOnTop);
        }
        else
            toyOverlay.Hide();

        overlay.Render(Settings, position, companion.Activity, animation.Advance(companion.Activity, elapsed, reduced), companion.FacingLeft);
    }

    private void HideLifeOverlays()
    {
        otherOverlay.Hide();
        toyOverlay.Hide();
        foreach (var item in roomOverlays)
            item.Hide();
    }

    private void PlaySound(Species species, int tone)
    {
        if (!Settings.Sounds || Settings.Volume == 0 || IsQuiet || focus.IsRunning)
            return;
        player?.Stop();
        player?.Dispose();
        wave?.Dispose();
        const int rate = 16000, samples = 2400;
        wave = new MemoryStream();
        using (var writer = new BinaryWriter(wave, System.Text.Encoding.ASCII, leaveOpen: true))
        {
            writer.Write("RIFF"u8); writer.Write(36 + samples * 2); writer.Write("WAVEfmt "u8);
            writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(rate);
            writer.Write(rate * 2); writer.Write((short)2); writer.Write((short)16);
            writer.Write("data"u8); writer.Write(samples * 2);
            for (int index = 0; index < samples; index++)
            {
                double t = (double)index / samples;
                double frequency = (species == Species.Cat ? 420 : 195) + tone * 40;
                double pulse = Math.Sin(index * frequency * 2 * Math.PI / rate) * Math.Sin(t * Math.PI);
                writer.Write((short)(pulse * Settings.Volume * 45));
            }
        }
        wave.Position = 0;
        player = new SoundPlayer(wave);
        try { player.Play(); }
        catch (InvalidOperationException) { }
    }
}
