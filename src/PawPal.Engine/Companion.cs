// SPDX-License-Identifier: Apache-2.0
using System;
using PawPal.Core;

namespace PawPal.Engine;

public sealed class Companion(Random random)
{
    private double remaining;

    private double offset;

    private int direction = 1;

    private double? destination;

    private double? destinationY;

    private double lift;

    public bool HasTarget => destination.HasValue;

    public bool Arrived { get; private set; }

    public Activity Activity { get; private set; }

    public bool FacingLeft => direction < 0;

    public PixelRect Step(PixelRect region, int scale, TimeSpan elapsed, bool reducedMotion, HabitatItem furniture = HabitatItem.None, double speed = 1.0)
    {
        int num = 48 * scale;
        if (num <= 0 || num > region.Width || num > region.Height)
        {
            throw new ArgumentOutOfRangeException("scale");
        }
        double num2 = Math.Clamp(elapsed.TotalSeconds, 0.0, 0.25);
        int num3 = Math.Max(0, (HabitatInventory.PlaceItem(region, furniture)?.X ?? region.Right) - region.X - num);
        offset = Math.Clamp(offset, 0.0, num3);
        Arrived = false;
        double? num4 = destination;
        if (num4.HasValue)
        {
            double valueOrDefault = num4.GetValueOrDefault();
            if (!reducedMotion)
            {
                double num5 = Math.Clamp(valueOrDefault - (double)region.X - (double)num / 2.0, 0.0, num3);
                num4 = destinationY;
                double num6;
                if (num4.HasValue)
                {
                    double valueOrDefault2 = num4.GetValueOrDefault();
                    num6 = Math.Clamp((double)region.Bottom - valueOrDefault2, 0.0, region.Height - num);
                }
                else
                {
                    num6 = 0.0;
                }
                double num7 = num6;
                double num8 = num5 - offset;
                double num9 = num7 - lift;
                double num10 = Math.Sqrt(num8 * num8 + num9 * num9);
                double num11 = (double)(29 * scale) * num2 * speed;
                if (num10 <= num11)
                {
                    offset = num5;
                    lift = num7;
                    React(Activity.Trick);
                    Arrived = true;
                }
                else
                {
                    if (num8 != 0.0)
                    {
                        direction = Math.Sign(num8);
                    }
                    offset += num8 * num11 / num10;
                    lift += num9 * num11 / num10;
                }
                goto IL_02f7;
            }
        }
        bool flag = !reducedMotion;
        if (!flag)
        {
            Activity activity = Activity;
            bool flag2 = (uint)(activity - 3) <= 6u;
            flag = flag2;
        }
        if (flag)
        {
            remaining -= num2;
            if (remaining <= 0.0)
            {
                ChooseActivity(num3);
            }
            if (Activity == Activity.Walk)
            {
                lift = Math.Max(0.0, lift - num2 * 29.0 * (double)scale);
                offset = Math.Clamp(offset + (double)direction * num2 * 29.0 * (double)scale * speed, 0.0, num3);
                if (offset == 0.0 || offset >= (double)num3)
                {
                    if (furniture == HabitatItem.Cushion && offset >= (double)num3)
                    {
                        Rest();
                    }
                    else
                    {
                        Activity = Activity.Idle;
                        remaining = ((furniture != HabitatItem.ToyBasket || !(offset >= (double)num3)) ? 1 : 3);
                    }
                }
            }
        }
        goto IL_02f7;
        IL_02f7:
        return new PixelRect(region.X + (int)Math.Round(offset), region.Bottom - num - (int)Math.Round(Math.Clamp(lift, 0.0, region.Height - num)), num, num);
    }

    public void Reset()
    {
        Activity = Activity.Idle;
        remaining = 2.5;
        offset = 0.0;
        lift = 0.0;
        direction = 1;
        destination = null;
    }

    public void React(Activity reaction)
    {
        if ((uint)(reaction - 3) > 6u)
        {
            throw new ArgumentOutOfRangeException("reaction");
        }
        destination = null;
        Activity = reaction;
        remaining = 1.8;
    }

    public void Chase(int screenX, int? screenY = null)
    {
        destination = screenX;
        destinationY = screenY;
        Activity = Activity.Walk;
    }

    public void Play()
    {
        destination = null;
        Activity = Activity.Walk;
        direction = ((!(offset > 0.0)) ? 1 : (-1));
        remaining = 3.0;
    }

    public void Rest()
    {
        destination = null;
        Activity = Activity.Sleep;
        remaining = 10.0;
    }

    private void ChooseActivity(int travel)
    {
        if (Activity != Activity.Idle)
        {
            Activity = Activity.Idle;
            remaining = 1.5 + random.NextDouble() * 2.0;
        }
        else if (travel > 0 && random.NextDouble() < 0.74)
        {
            Activity = Activity.Walk;
            direction = ((offset <= 0.0) ? 1 : ((offset >= (double)travel) ? (-1) : ((random.Next(2) != 0) ? 1 : (-1))));
            remaining = 1.5 + random.NextDouble() * 2.5;
        }
        else
        {
            Rest();
        }
    }
}
