// SPDX-License-Identifier: Apache-2.0
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using PawPal.Core;

namespace PawPal;

internal static class DashboardTheme
{
    private static readonly string[] Keys =
        ["Background", "Panel", "Surface", "Elevated", "Stroke", "Accent", "Mint", "Rose", "Text", "Quiet", "AccentText"];

    private static readonly Dictionary<Theme, string[]> Palettes = new()
    {
        [Theme.Cozy] = ["14151B", "1B1C24", "252631", "323341", "454558", "C3AAEE", "A8D9BE", "F1ABBE", "F4F2F8", "B8B6C7", "211929"],
        [Theme.Dawn] = ["F6EEE8", "FFFAF5", "F2E6DE", "EAD8CC", "8A7066", "693C71", "31674F", "A5375A", "291D2C", "5E485E", "FFF8FF"],
        [Theme.HighContrast] = ["000000", "0A0A0A", "171717", "242424", "DFDFDF", "FFE568", "A2F0C3", "FFBED7", "FFFFFF", "F2F2F2", "000000"]
    };

    public static void Apply(ResourceDictionary resources, Theme theme)
    {
        var palette = Palettes[theme];
        for (int i = 0; i < Keys.Length; i++)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#" + palette[i]));
            brush.Freeze();
            resources[Keys[i]] = brush;
        }
    }
}
