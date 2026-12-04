// SPDX-License-Identifier: Apache-2.0
using System.Text.Json.Serialization;

namespace PawPal.Core;

[JsonConverter(typeof(JsonStringEnumConverter<Species>))]
public enum Species { Cat, Dog }

[JsonConverter(typeof(JsonStringEnumConverter<Theme>))]
public enum Theme { Cozy, Dawn, HighContrast }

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
    public Theme Theme { get; init; }
    public Coat Coat { get; init; }
    public HabitatItem Furniture { get; init; }
    public string Greeting { get; init; } = "";
    public CareState Care { get; init; } = new();
    public bool Hidden { get; init; }

    public bool IsValid() =>
        Schema == CurrentSchema && Enum.IsDefined(Species) && Enum.IsDefined(Theme) && Enum.IsDefined(Coat) && Enum.IsDefined(Furniture)
        && StudioPack.IsGreeting(Greeting) && Care is not null && Care.IsValid()
        && Name is not null && Name.Length <= MaxNameLength && !Name.Any(char.IsControl)
        && Monitor is not null && Monitor.Length <= 128 && SpriteScale is >= 1 and <= 3
        && (Region is not { } region ||
            (Habitat.IsUsable(region) && region.X is >= -100_000 and <= 100_000
             && region.Y is >= -100_000 and <= 100_000
             && region.Width <= 100_000 && region.Height <= 100_000));
}
