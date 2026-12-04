// SPDX-License-Identifier: Apache-2.0
using System;
using System.Collections.Generic;
using System.Windows.Media.Imaging;
using PawPal.Core;
using PawPal.Engine;

namespace PawPal;

internal static class Sprites
{
    private static readonly Dictionary<(Species, Activity, int), BitmapImage> Cache = new();

    public static BitmapImage Get(Species species, Activity activity = Activity.Idle, int frame = 0)
    {
        var key = (species, activity, frame);
        if (!Cache.TryGetValue(key, out var image))
        {
            string path = $"pack://application:,,,/Art/{species}/{activity}-{frame}.png".ToLowerInvariant();
            image = new BitmapImage(new Uri(path));
            image.Freeze();
            Cache.Add(key, image);
        }
        return image;
    }
}
