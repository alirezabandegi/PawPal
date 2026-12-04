// SPDX-License-Identifier: Apache-2.0
using System;
using System.Linq;

namespace PawPal.Core;

public sealed record PlayroomProgress
{
    public int Lessons { get; init; }

    public int Grooming { get; init; }

    public int Puzzles { get; init; }

    public int Courses { get; init; }

    public int Teamwork { get; init; }

    public int Clicker { get; init; }

    public PlayStyle Style { get; init; }

    public ToyDesign Toy { get; init; } = new ToyDesign();

    public string[] Treasures { get; init; } = Array.Empty<string>();

    public DateOnly LastDelivery { get; init; }

    public DatedLetter? Letter { get; init; }

    public bool IsValid() =>
        Lessons is >= 0 and <= 9999 && Grooming is >= 0 and <= 9999
        && Puzzles is >= 0 and <= 9999 && Courses is >= 0 and <= 9999
        && Teamwork is >= 0 and <= 9999 && Clicker is >= 0 and <= 9999
        && Enum.IsDefined(Style) && Toy is not null && Toy.IsValid()
        && Treasures is { Length: <= 8 }
        && Treasures.All(value => TextRules.IsValid(value, 24) && value.Length != 0)
        && (Letter is null || Letter.IsValid());

    public bool Equals(PlayroomProgress? other) => ReferenceEquals(this, other) || other is not null
        && (Lessons, Grooming, Puzzles, Courses, Teamwork, Clicker, Style, Toy, LastDelivery, Letter)
            .Equals((other.Lessons, other.Grooming, other.Puzzles, other.Courses, other.Teamwork,
                other.Clicker, other.Style, other.Toy, other.LastDelivery, other.Letter))
        && SaveValues.Equal(Treasures, other.Treasures);

    public override int GetHashCode()
    {
        return HashCode.Combine((Lessons, Grooming, Puzzles, Courses, Teamwork, Clicker, Style, Toy, LastDelivery, Letter), SaveValues.Hash(Treasures));
    }
}
