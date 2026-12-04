// SPDX-License-Identifier: Apache-2.0
using PawPal.Core;

namespace PawPal.Engine;

public enum Activity { Idle, Walk, Sleep, Eat, Greet }

public sealed class Companion(Random random)
{
    private double remaining;
    private double offset;
    private int direction = 1;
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
        if (!reducedMotion || Activity is Activity.Eat or Activity.Greet)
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
    }

    public void React(Activity reaction)
    {
        if (reaction is not (Activity.Eat or Activity.Greet))
            throw new ArgumentOutOfRangeException(nameof(reaction));
        Activity = reaction;
        remaining = 1.8;
    }

    public void Play()
    {
        Activity = Activity.Walk;
        direction = offset > 0 ? -1 : 1;
        remaining = 3;
    }

    public void Rest()
    {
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
