// SPDX-License-Identifier: Apache-2.0
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PawPal.Core;
using PawPal.Engine;

namespace PawPal;

internal static class Sprites
{
    private static readonly Dictionary<(PetStyle, Species, Activity, int, Coat), BitmapSource> Cache = new();

    private static readonly Dictionary<PetStyle, ZipArchive> Packs = new();
    private static readonly Dictionary<(PetStyle, HabitatItem, RoomColor), BitmapSource> Furniture = new();

    public static BitmapSource Get(Species species, Activity activity = Activity.Idle, int frame = 0,
        Coat coat = Coat.Original, PetStyle style = PetStyle.ClassicPixel)
    {
        activity = activity switch
        {
            Activity.Groom => species == Species.Cat ? Activity.Eat : Activity.Greet,
            Activity.Dream => Activity.Sleep,
            _ => activity
        };
        var key = (style, species, activity, frame, coat);
        if (!Cache.TryGetValue(key, out var image))
        {
            string path = $"{species}/{activity}-{frame}.png".ToLowerInvariant();
            image = coat == Coat.Original
                ? style == PetStyle.ClassicPixel
                    ? new BitmapImage(new Uri($"pack://application:,,,/Art/{path}"))
                    : LoadStyleArt(style, path)
                : Recolor(Get(species, activity, frame, style: style), coat, style);
            image.Freeze();
            Cache.Add(key, image);
        }
        return image;
    }

    public static BitmapSource GetFurniture(PetStyle style, HabitatItem item, RoomColor color)
    {
        var key = (style, item, color);
        if (!Furniture.TryGetValue(key, out var image))
        {
            image = color == RoomColor.Original
                ? LoadStyleArt(style, $"room/{item.ToString().ToLowerInvariant()}.png")
                : TintFurniture(GetFurniture(style, item, RoomColor.Original), color);
            image.Freeze();
            Furniture.Add(key, image);
        }
        return image;
    }

    private static BitmapSource LoadStyleArt(PetStyle style, string path)
    {
        if (!Packs.TryGetValue(style, out var archive))
        {
            var name = style.ToString().ToLowerInvariant();
            var pack = Application.GetResourceStream(new Uri($"pack://application:,,,/Art/Styles/{name}.zip"));
            archive = new ZipArchive(pack.Stream);
            Packs.Add(style, archive);
        }
        using var entry = archive.GetEntry(path)!.Open();
        using var memory = new MemoryStream();
        entry.CopyTo(memory);
        memory.Position = 0;
        return BitmapFrame.Create(memory, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
    }

    private static BitmapSource TintFurniture(BitmapSource source, RoomColor color)
    {
        var hue = color switch
        {
            RoomColor.Lavender => Color.FromRgb(196, 159, 236),
            RoomColor.Mint => Color.FromRgb(124, 214, 174),
            _ => Color.FromRgb(235, 166, 112)
        };
        return EditPixels(source, pixels =>
        {
            for (int i = 0; i < pixels.Length; i += 4)
            {
                double light = (pixels[i + 2] * 3 + pixels[i + 1] * 5 + pixels[i] * 2) / 1800.0;
                pixels[i] = (byte)Math.Min(255, hue.B * light);
                pixels[i + 1] = (byte)Math.Min(255, hue.G * light);
                pixels[i + 2] = (byte)Math.Min(255, hue.R * light);
            }
        });
    }

    private static BitmapSource Recolor(BitmapSource source, Coat coat, PetStyle style) =>
        EditPixels(source, pixels =>
        {
            for (int i = 0; i < pixels.Length; i += 4)
            {
                int blue = pixels[i], green = pixels[i + 1], red = pixels[i + 2];
                if (pixels[i + 3] == 0 || (style == PetStyle.RetroLcd
                    ? green < 90 : red < green + 14 || green < blue + 8))
                    continue;
                int value = (red * 3 + green * 5 + blue * 2) / 10;
                if (style == PetStyle.RetroLcd)
                {
                    var offset = coat == Coat.Silver ? 24 : -25;
                    pixels[i] = (byte)Math.Clamp(blue + offset, 0, 255);
                    pixels[i + 1] = (byte)Math.Clamp(green + offset, 0, 255);
                    pixels[i + 2] = (byte)Math.Clamp(red + offset, 0, 255);
                    continue;
                }
                pixels[i] = (byte)Math.Clamp(value + (coat == Coat.Silver ? 16 : -26), 0, 255);
                pixels[i + 1] = (byte)Math.Clamp(value - (coat == Coat.Silver ? 0 : 17), 0, 255);
                pixels[i + 2] = (byte)Math.Clamp(value + (coat == Coat.Silver ? -8 : 13), 0, 255);
            }
        });

    private static BitmapSource EditPixels(BitmapSource source, Action<byte[]> edit)
    {
        var bitmap = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        int stride = bitmap.PixelWidth * 4;
        byte[] pixels = new byte[stride * bitmap.PixelHeight];
        bitmap.CopyPixels(pixels, stride, 0);
        edit(pixels);
        return BitmapSource.Create(bitmap.PixelWidth, bitmap.PixelHeight, bitmap.DpiX, bitmap.DpiY,
            PixelFormats.Bgra32, null, pixels, stride);
    }
}
