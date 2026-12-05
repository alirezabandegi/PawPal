// SPDX-License-Identifier: Apache-2.0
using System.Text.Json.Serialization;

namespace PawPal.Core;

[JsonConverter(typeof(JsonStringEnumConverter<Species>))]
public enum Species { Cat, Dog }

[JsonConverter(typeof(JsonStringEnumConverter<Theme>))]
public enum Theme { Cozy, Dawn, HighContrast }

[JsonConverter(typeof(JsonStringEnumConverter<PetStyle>))]
public enum PetStyle { ClassicPixel, CozyStorybook, DeskDoodle, PaperCutout, RetroLcd, Soft3D }

public sealed record Preferences
{
    public const int CurrentSchema = 1;
    public const int MaxNameLength = 24;

    public int Schema { get; init; } = CurrentSchema;
    public Species Species { get; init; }
    public string Name { get; init; } = "";
    public string Monitor { get; init; } = "";
    public PixelRect? Region { get; init; }
    public int SpriteScale { get; init; } = 2;
    public bool AlwaysOnTop { get; init; } = true;
    public bool ClickThrough { get; init; }
    public bool ReducedMotion { get; init; }
    public PetStyle PetStyle { get; init; }
    public Theme Theme { get; init; }
    public Coat Coat { get; init; }
    public HabitatItem Furniture { get; init; }
    public string Greeting { get; init; } = "";
    public CareState Care { get; init; } = new();
    public bool Hidden { get; init; }

    public CompanionLife Life { get; init; } = new();
    public PetProfile? OtherPet { get; init; }
    public bool SharedHabitat { get; init; }
    public bool GentleCare { get; init; }
    public bool QuietHours { get; init; }
    public bool QuietHide { get; init; }
    public int QuietStart { get; init; } = 22 * 60;
    public int QuietEnd { get; init; } = 7 * 60;
    public Reminder[] Reminders { get; init; } = [];
    public SavedHabitat[] Habitats { get; init; } = [];
    public RoomItem[] Room { get; init; } = [];
    public int Volume { get; init; }
    public bool Sounds { get; init; }
    public DesktopAutomation Automation { get; init; } = new();
    public bool HideGettingStartedTips { get; init; }
    public bool ReminderBubble { get; init; }

    public bool IsValid() =>
        Schema == CurrentSchema && Enum.IsDefined(Species) && Enum.IsDefined(PetStyle) && Enum.IsDefined(Theme) && Enum.IsDefined(Coat) && Enum.IsDefined(Furniture)
        && StudioPack.IsGreeting(Greeting) && Care is not null && Care.IsValid()
        && Name is not null && Name.Length <= MaxNameLength && !Name.Any(char.IsControl)
        && Monitor is not null && Monitor.Length <= 128 && SpriteScale is >= 1 and <= 3
        && (Region is not { } region || ValidRegion(region))
        && Life is not null && Life.IsValid() && QuietStart is >= 0 and < 1440 && QuietEnd is >= 0 and < 1440
        && Volume is >= 0 and <= 100 && Automation is not null && Automation.IsValid()
        && Reminders is { Length: <= 8 } && Reminders.All(item => item is not null && item.IsValid())
        && Reminders.Distinct().Count() == Reminders.Length
        && Habitats is { Length: <= 8 } && Habitats.All(item => item is not null && item.IsValid())
        && Habitats.Select(item => item.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() == Habitats.Length
        && Room is { Length: <= 8 } && Room.All(item => item is not null && item.IsValid())
        && Room.Select(item => (item.Position, item.Depth)).Distinct().Count() == Room.Length
        && (OtherPet is null || (OtherPet.IsValid() && OtherPet.Species != Species));

    private (int, Species, string, string, PixelRect?, int, bool, bool, bool, Theme, Coat, HabitatItem, string,
        CareState, bool, CompanionLife, PetProfile?, bool, bool, bool, bool, int, int, int, bool, bool) ValueFields => (Schema, Species, Name, Monitor, Region, SpriteScale, AlwaysOnTop,
        ClickThrough, ReducedMotion, Theme, Coat, Furniture, Greeting, Care, Hidden, Life, OtherPet,
        SharedHabitat, GentleCare, QuietHours, QuietHide, QuietStart, QuietEnd, Volume, Sounds, ReminderBubble);

    public bool Equals(Preferences? other) => ReferenceEquals(this, other) || other is not null
        && PetStyle == other.PetStyle && HideGettingStartedTips == other.HideGettingStartedTips && Automation == other.Automation && ValueFields.Equals(other.ValueFields) && SaveValues.Equal(Reminders, other.Reminders)
        && SaveValues.Equal(Habitats, other.Habitats) && SaveValues.Equal(Room, other.Room);

    public override int GetHashCode() => HashCode.Combine(ValueFields, PetStyle, Automation, HideGettingStartedTips, SaveValues.Hash(Reminders),
        SaveValues.Hash(Habitats), SaveValues.Hash(Room));

    internal static bool ValidRegion(PixelRect region) =>
        Habitat.IsUsable(region) && region.X is >= -100_000 and <= 100_000
        && region.Y is >= -100_000 and <= 100_000 && region.Width <= 100_000 && region.Height <= 100_000;
}
