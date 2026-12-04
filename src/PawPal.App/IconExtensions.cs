// SPDX-License-Identifier: Apache-2.0
using System.Drawing;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace PawPal;

internal static class IconExtensions
{
    public static BitmapSource ToBitmapSource(this Icon icon) =>
        Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
}
