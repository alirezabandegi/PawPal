// SPDX-License-Identifier: Apache-2.0
using PawPal.Core;

namespace PawPal.Engine;

public static class CompanionRoutines
{
    public static bool IsQuiet(Preferences preferences, DateTimeOffset local)
    {
        int now = local.Hour * 60 + local.Minute;
        int start = preferences.QuietStart;
        int end = preferences.QuietEnd;
        return preferences.QuietHours && (start < end ? now >= start && now < end : now >= start || now < end);
    }

    public static CompanionLife Remember(CompanionLife life, DateTimeOffset now, string title, string note = "") =>
        life with { Memories = [new(now, title, note), .. life.Memories.Take(11)] };

    public static string Welcome(PetProfile pet, DateTimeOffset local)
    {
        if (local.Month == 12 && local.Hour >= 17)
            return $"{pet.Name} curls up for a winter evening.";
        if (local.Hour < 10)
            return $"{pet.Name} stretches to greet the morning.";
        return pet.Care.Temperament switch
        {
            Temperament.Gentle => $"{pet.Name} is glad to sit with you again.",
            Temperament.Playful => $"{pet.Name} is ready for another game.",
            _ => $"{pet.Name} wants to see what’s new in the room."
        };
    }

    public static PixelRect PlaceRoomItem(PixelRect region, RoomItem item) =>
        new(region.X + (region.Width - HabitatInventory.ItemWidth) * item.Position / 100,
            region.Y + (region.Height - HabitatInventory.ItemHeight) * item.Depth / 100, HabitatInventory.ItemWidth, HabitatInventory.ItemHeight);
}
