// SPDX-License-Identifier: Apache-2.0
namespace PawPal.Core;

/// <summary>A rectangle in physical desktop pixels, with exclusive right and bottom edges.</summary>
public readonly record struct PixelRect(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;

    public bool Contains(PixelRect other) =>
        other.X >= X && other.Y >= Y && other.Right <= Right && other.Bottom <= Bottom;

    public PixelRect FitInside(PixelRect area)
    {
        int width = Math.Clamp(Width, 0, area.Width);
        int height = Math.Clamp(Height, 0, area.Height);
        return new(Math.Clamp(X, area.X, area.Right - width),
            Math.Clamp(Y, area.Y, area.Bottom - height), width, height);
    }

    public static PixelRect FromCorners(int startX, int startY, int endX, int endY) =>
        new(Math.Min(startX, endX), Math.Min(startY, endY),
            Math.Abs(endX - startX), Math.Abs(endY - startY));
}

public enum HabitatCorner { BottomLeft, BottomRight, TopLeft, TopRight }

public static class Habitat
{
    public const int MinimumWidth = 240;
    public const int MinimumHeight = 176;
    public const int SpriteSize = 48;

    public static bool IsUsable(PixelRect area) =>
        area.Width >= MinimumWidth && area.Height >= MinimumHeight;

    public static PixelRect Preset(PixelRect workArea, HabitatCorner corner)
    {
        const int margin = 24;
        int width = Math.Min(420, workArea.Width - margin * 2);
        int height = Math.Min(220, workArea.Height - margin * 2);
        if (width < MinimumWidth || height < MinimumHeight)
            return workArea;

        int left = corner is HabitatCorner.BottomLeft or HabitatCorner.TopLeft
            ? workArea.X + margin : workArea.Right - margin - width;
        int top = corner is HabitatCorner.TopLeft or HabitatCorner.TopRight
            ? workArea.Y + margin : workArea.Bottom - margin - height;
        return new(left, top, width, height);
    }
}
