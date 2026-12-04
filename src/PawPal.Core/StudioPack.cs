// SPDX-License-Identifier: Apache-2.0
namespace PawPal.Core;

public sealed record StudioPack
{
    public const int MaxBytes = 8192;
    public const int MaxGreetingLength = 100;
    public int Format { get; init; }
    public Coat Coat { get; init; }
    public HabitatItem Furniture { get; init; }
    public Temperament Personality { get; init; }
    public string Greeting { get; init; } = "";

    public bool IsValid() => Format == 1
        && Enum.IsDefined(Coat) && Enum.IsDefined(Furniture) && Enum.IsDefined(Personality)
        && IsGreeting(Greeting);

    public static bool IsGreeting(string? value) =>
        value is { Length: <= MaxGreetingLength } && !value.Any(char.IsControl);
}
