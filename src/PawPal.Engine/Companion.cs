// SPDX-License-Identifier: Apache-2.0
using PawPal.Core;

namespace PawPal.Engine;

public enum Activity { Idle, Walk, Sleep, Eat, Greet, Yawn, Nudge, Trick }

public sealed class Companion(Random random)
{
    private double remaining;
    private double offset;
    private int direction = 1;
    private double? destination;
    public bool Arrived { get; private set; }
    public Activity Activity { get; private set; }
    public bool FacingLeft => direction < 0;

    public PixelRect Step(PixelRect region, int scale, TimeSpan elapsed, bool reducedMotion, HabitatItem furniture = HabitatItem.None)
    {
        int size = Habitat.SpriteSize * scale;
        if (size <= 0 || size > region.Width || size > region.Height)
            throw new ArgumentOutOfRangeException(nameof(scale));

        double seconds = Math.Clamp(elapsed.TotalSeconds, 0, 0.25);
        var item = HabitatInventory.PlaceItem(region, furniture);
        int travel = Math.Max(0, (item?.X ?? region.Right) - region.X - size);
        offset = Math.Clamp(offset, 0, travel);
        Arrived = false;
        if (destination is { } target && !reducedMotion)
        {
            double end = Math.Clamp(target - region.X - size / 2.0, 0, travel);
            double distance = end - offset;
            if (Math.Abs(distance) <= 29 * scale * seconds)
            {
                offset = end;
                destination = null;
                Arrived = true;
                React(Activity.Trick);
            }
            else
            {
                direction = Math.Sign(distance);
                offset += direction * seconds * 29 * scale;
            }
        }
        else if (!reducedMotion || Activity is Activity.Eat or Activity.Greet or Activity.Yawn or Activity.Nudge or Activity.Trick)
        {
            remaining -= seconds;
            if (remaining <= 0)
                ChooseActivity(travel);

            if (Activity == Activity.Walk)
            {
                offset = Math.Clamp(offset + direction * seconds * 29 * scale, 0, travel);
                if (offset is 0 || offset >= travel)
                {
                    if (furniture == HabitatItem.Cushion && offset >= travel)
                        Rest();
                    else
                    {
                        Activity = Activity.Idle;
                        remaining = furniture == HabitatItem.ToyBasket && offset >= travel ? 3 : 1;
                    }
                }
            }
        }

        return new(region.X + (int)Math.Round(offset), region.Bottom - size, size, size);
    }

    public void Reset()
    {
        Activity = Activity.Idle;
        remaining = 2.5;
        offset = 0;
        direction = 1;
        destination = null;
    }

    public void React(Activity reaction)
    {
        if (reaction is not (Activity.Eat or Activity.Greet or Activity.Yawn or Activity.Nudge or Activity.Trick))
            throw new ArgumentOutOfRangeException(nameof(reaction));
        destination = null;
        Activity = reaction;
        remaining = 1.8;
    }

    public void Chase(int screenX)
    {
        destination = screenX;
        Activity = Activity.Walk;
    }

    public void Play()
    {
        destination = null;
        Activity = Activity.Walk;
        direction = offset > 0 ? -1 : 1;
        remaining = 3;
    }

    public void Rest()
    {
        destination = null;
        Activity = Activity.Sleep;
        remaining = 10;
    }

    private void ChooseActivity(int travel)
    {
        if (Activity != Activity.Idle)
        {
            Activity = Activity.Idle;
            remaining = 1.5 + random.NextDouble() * 2;
        }
        else if (travel > 0 && random.NextDouble() < 0.74)
        {
            Activity = Activity.Walk;
            direction = offset <= 0 ? 1 : offset >= travel ? -1 : (random.Next(2) == 0 ? -1 : 1);
            remaining = 1.5 + random.NextDouble() * 2.5;
        }
        else
        {
            Rest();
        }
    }
}
