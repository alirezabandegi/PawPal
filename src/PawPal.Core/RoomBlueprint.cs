// SPDX-License-Identifier: Apache-2.0
using System.Linq;

namespace PawPal.Core;

public sealed record RoomBlueprint(string Name, int Width, int Height, RoomItem[] Items)
{
    public bool IsValid()
    {
        if (TextRules.IsValid(Name, 24) && Name.Length != 0 && Preferences.ValidRegion(new PixelRect(0, 0, Width, Height)))
        {
            RoomItem[] items = Items;
            if (items != null && items.Length <= 8 && Items.All((RoomItem item) => item?.IsValid() ?? false))
            {
                return Items.Select((RoomItem item) => (Position: item.Position, Depth: item.Depth)).Distinct().Count() == Items.Length;
            }
        }
        return false;
    }
}
