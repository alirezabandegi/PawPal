// SPDX-License-Identifier: Apache-2.0
using System.Text.Json.Serialization;

namespace PawPal.Core;

[JsonConverter(typeof(JsonStringEnumConverter<Temperament>))]
public enum Temperament { Curious, Gentle, Playful }

[JsonConverter(typeof(JsonStringEnumConverter<CareMoment>))]
public enum CareMoment { Fed, Played, Talked, Napped }

public sealed record BondEntry(DateTimeOffset When, CareMoment Moment);

public sealed record CareState
{
    public DateTimeOffset UpdatedAt { get; init; }
    public double Fullness { get; init; } = 85;
    public double Fun { get; init; } = 75;
    public double Energy { get; init; } = 85;
    public Temperament Temperament { get; init; }

    public DateTimeOffset AdoptedAt { get; init; }
    public int Bond { get; init; }
    public CareMoment Favorite { get; init; } = CareMoment.Played;
    public BondEntry[] Journal { get; init; } = [];

    public bool IsValid() => IsMeter(Fullness) && IsMeter(Fun) && IsMeter(Energy)
        && Enum.IsDefined(Temperament) && Enum.IsDefined(Favorite) && Bond is >= 0 and <= 9999
        && Journal is { Length: <= 12 } && Journal.All(entry => entry is not null && Enum.IsDefined(entry.Moment));

    private static bool IsMeter(double value) => value is >= 0 and <= 100;
}
