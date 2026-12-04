// SPDX-License-Identifier: Apache-2.0
using System;
using System.Linq;

namespace PawPal.Core;

public sealed record DesktopAutomation
{
    public bool FullscreenPause { get; init; }

    public bool BatterySaver { get; init; }

    public bool GlobalShortcuts { get; init; }

    public AppPetRule[] Rules { get; init; } = Array.Empty<AppPetRule>();

    public bool IsValid() => Rules is { Length: <= 8 } && Rules.All(rule => rule is not null && rule.IsValid())
        && Rules.Select(rule => rule.Process).Distinct(StringComparer.OrdinalIgnoreCase).Count() == Rules.Length;

    public bool Equals(DesktopAutomation? other) => ReferenceEquals(this, other) || other is not null
        && FullscreenPause == other.FullscreenPause && BatterySaver == other.BatterySaver
        && GlobalShortcuts == other.GlobalShortcuts && SaveValues.Equal(Rules, other.Rules);

    public override int GetHashCode()
    {
        return HashCode.Combine(FullscreenPause, BatterySaver, GlobalShortcuts, SaveValues.Hash(Rules));
    }
}
