// SPDX-License-Identifier: Apache-2.0
using System;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PawPal.Core;
using PawPal.Engine;

namespace PawPal;

internal static class Sprites
{
    private static readonly Dictionary<(Species, Activity, int, Coat), BitmapSource> Cache = new();

    public static BitmapSource Get(Species species, Activity activity = Activity.Idle, int frame = 0, Coat coat = Coat.Original)
    {
        activity = activity switch
        {
            Activity.Groom => species == Species.Cat ? Activity.Eat : Activity.Greet,
            Activity.Dream => Activity.Sleep,
            _ => activity
        };
        var key = (species, activity, frame, coat);
        if (!Cache.TryGetValue(key, out var image))
        {
            string path = $"pack://application:,,,/Art/{species}/{activity}-{frame}.png".ToLowerInvariant();
            image = coat == Coat.Original
                ? new BitmapImage(new Uri(path))
                : Recolor(Get(species, activity, frame), coat);
            image.Freeze();
            Cache.Add(key, image);
        }
        return image;
    }

    private static BitmapSource Recolor(BitmapSource source, Coat coat)
    {
        var bitmap = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        int stride = bitmap.PixelWidth * 4;
        byte[] pixels = new byte[stride * bitmap.PixelHeight];
        bitmap.CopyPixels(pixels, stride, 0);
        for (int i = 0; i < pixels.Length; i += 4)
        {
            int blue = pixels[i], green = pixels[i + 1], red = pixels[i + 2];
            if (pixels[i + 3] == 0 || red < green + 14 || green < blue + 8)
                continue;
            int value = (red * 3 + green * 5 + blue * 2) / 10;
            pixels[i] = (byte)Math.Clamp(value + (coat == Coat.Silver ? 16 : -26), 0, 255);
            pixels[i + 1] = (byte)Math.Clamp(value - (coat == Coat.Silver ? 0 : 17), 0, 255);
            pixels[i + 2] = (byte)Math.Clamp(value + (coat == Coat.Silver ? -8 : 13), 0, 255);
        }
        return BitmapSource.Create(bitmap.PixelWidth, bitmap.PixelHeight, bitmap.DpiX, bitmap.DpiY,
            PixelFormats.Bgra32, null, pixels, stride);
    }
}
