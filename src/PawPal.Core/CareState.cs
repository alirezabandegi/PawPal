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
    public double Hydration { get; init; } = 90;
    public double Fun { get; init; } = 75;
    public double Energy { get; init; } = 85;
    public Temperament Temperament { get; init; }

    public DateTimeOffset AdoptedAt { get; init; }
    public int Bond { get; init; }
    public CareMoment Favorite { get; init; } = CareMoment.Played;
    public BondEntry[] Journal { get; init; } = [];

    public bool IsValid() => IsMeter(Fullness) && IsMeter(Hydration) && IsMeter(Fun) && IsMeter(Energy)
        && Enum.IsDefined(Temperament) && Enum.IsDefined(Favorite) && Bond is >= 0 and <= 9999
        && Journal is { Length: <= 12 } && Journal.All(entry => entry is not null && Enum.IsDefined(entry.Moment));

    public bool Equals(CareState? other) => other is not null
        && UpdatedAt == other.UpdatedAt && Fullness.Equals(other.Fullness) && Hydration.Equals(other.Hydration)
        && Fun.Equals(other.Fun) && Energy.Equals(other.Energy) && Temperament == other.Temperament
        && AdoptedAt == other.AdoptedAt && Bond == other.Bond && Favorite == other.Favorite
        && (ReferenceEquals(Journal, other.Journal) ||
            (Journal is not null && other.Journal is not null && Journal.SequenceEqual(other.Journal)));

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(HashCode.Combine(UpdatedAt, Fullness, Fun, Energy, Temperament, AdoptedAt, Bond, Favorite));
        hash.Add(Hydration);
        if (Journal is not null)
        {
            foreach (var entry in Journal)
                hash.Add(entry);
        }
        return hash.ToHashCode();
    }

    private static bool IsMeter(double value) => value is >= 0 and <= 100;
}
