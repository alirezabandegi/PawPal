// SPDX-License-Identifier: Apache-2.0
using System.Text.Json.Serialization;

namespace PawPal.Core;

[JsonConverter(typeof(JsonStringEnumConverter<Temperament>))]
public enum Temperament { Curious, Gentle, Playful }

public sealed record CareState
{
    public DateTimeOffset UpdatedAt { get; init; }
    public double Fullness { get; init; } = 85;
    public double Fun { get; init; } = 75;
    public double Energy { get; init; } = 85;
    public Temperament Temperament { get; init; }

    public bool IsValid() => IsMeter(Fullness) && IsMeter(Fun) && IsMeter(Energy)
        && Enum.IsDefined(Temperament);

    private static bool IsMeter(double value) => value is >= 0 and <= 100;
}
