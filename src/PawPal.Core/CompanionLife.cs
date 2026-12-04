// SPDX-License-Identifier: Apache-2.0
using System.Text.Json.Serialization;

namespace PawPal.Core;

[JsonConverter(typeof(JsonStringEnumConverter<Accessory>))]
public enum Accessory { None, Bandana, Collar }

public sealed record Memory(DateTimeOffset When, string Title, string Note = "");
public sealed record Reminder(int Minute, string Activity)
{
    public bool IsValid() => Minute is >= 0 and < 1440 && Activity is "Feed" or "Play" or "Check in";
}
public sealed record RoomItem(HabitatItem Item, int Position, RoomColor Color = RoomColor.Original, int Depth = 100)
{
    public bool IsValid() => Item != HabitatItem.None && Enum.IsDefined(Item) && Position is >= 0 and <= 100 && Depth is >= 0 and <= 100 && Enum.IsDefined(Color);
}
public sealed record SavedHabitat(string Name, string Monitor, PixelRect Region, RoomItem[] Items)
{
    public bool IsValid() => TextRules.IsValid(Name, 24) && Name.Length > 0
        && TextRules.IsValid(Monitor, 128) && Preferences.ValidRegion(Region)
        && Items is { Length: <= 8 } && Items.All(item => item is not null && item.IsValid())
        && Items.Select(item => (item.Position, item.Depth)).Distinct().Count() == Items.Length;

    public bool Equals(SavedHabitat? other) => ReferenceEquals(this, other) || other is not null
        && Name == other.Name && Monitor == other.Monitor && Region == other.Region && SaveValues.Equal(Items, other.Items);

    public override int GetHashCode() => HashCode.Combine(Name, Monitor, Region, SaveValues.Hash(Items));
}

public sealed record CompanionLife
{
    public int FocusSessions { get; init; }
    public int ToyPlays { get; init; }
    public Accessory Accessory { get; init; }
    public PlayroomProgress Playroom { get; init; } = new();
    public Memory[] Memories { get; init; } = [];

    public bool IsValid() => FocusSessions is >= 0 and <= 9999 && ToyPlays is >= 0 and <= 9999
        && Enum.IsDefined(Accessory) && IsUnlocked(Accessory)
        && Playroom is not null && Playroom.IsValid()
        && Memories is { Length: <= 12 } && Memories.All(memory => memory is not null
            && TextRules.IsValid(memory.Title, 48) && TextRules.IsValid(memory.Note, 120));

    public bool Equals(CompanionLife? other) => ReferenceEquals(this, other) || other is not null
        && FocusSessions == other.FocusSessions && ToyPlays == other.ToyPlays && Accessory == other.Accessory
        && Playroom == other.Playroom && SaveValues.Equal(Memories, other.Memories);

    public override int GetHashCode() => HashCode.Combine(FocusSessions, ToyPlays, Accessory, Playroom, SaveValues.Hash(Memories));

    public bool IsUnlocked(Accessory accessory) => accessory switch
    {
        Accessory.None => true,
        Accessory.Bandana => ToyPlays >= 3,
        Accessory.Collar => FocusSessions >= 3,
        _ => false
    };
}

public sealed record PetProfile(Species Species, string Name, Coat Coat, string Greeting, CareState Care, CompanionLife Life)
{
    public bool IsValid() => Enum.IsDefined(Species) && Enum.IsDefined(Coat) && TextRules.IsValid(Name, 24)
        && Name.Length > 0 && StudioPack.IsGreeting(Greeting) && Care is not null && Care.IsValid()
        && Life is not null && Life.IsValid();

    public static PetProfile From(Preferences preferences) =>
        new(preferences.Species, preferences.Name, preferences.Coat, preferences.Greeting, preferences.Care, preferences.Life);

    public Preferences ApplyTo(Preferences preferences) => preferences with
    {
        Species = Species, Name = Name, Coat = Coat, Greeting = Greeting, Care = Care, Life = Life
    };
}

public static class TextRules
{
    public static bool IsValid(string? text, int length) =>
        text is not null && text.Length <= length && !text.Any(char.IsControl);
}

internal static class SaveValues
{
    internal static bool Equal<T>(T[]? left, T[]? right) => ReferenceEquals(left, right) ||
        left is not null && right is not null && left.SequenceEqual(right);

    internal static int Hash<T>(T[]? values)
    {
        if (values is null)
            return 0;
        var hash = new HashCode();
        foreach (var value in values)
            hash.Add(value);
        return hash.ToHashCode();
    }
}
