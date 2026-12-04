// SPDX-License-Identifier: Apache-2.0
using System.Text.Json.Serialization;

namespace PawPal.Core;

[JsonConverter(typeof(JsonStringEnumConverter<HabitatItem>))]
public enum HabitatItem { None, Cushion, ToyBasket, ScratchingPost, DogBed, WindowPerch, Ramp, Shelf, Hideout, Tunnel, Blanket, Door, FoodBowl, WaterBowl, CardboardBox, Plant }

[JsonConverter(typeof(JsonStringEnumConverter<Coat>))]
public enum Coat { Original, Silver, Cocoa }

public static class HabitatInventory
{
    public const int ItemWidth = 56;
    public const int ItemHeight = 28;

    public static PixelRect? PlaceItem(PixelRect habitat, HabitatItem item) => item == HabitatItem.None
        ? null : new(habitat.Right - ItemWidth - 8, habitat.Bottom - ItemHeight, ItemWidth, ItemHeight);
}
