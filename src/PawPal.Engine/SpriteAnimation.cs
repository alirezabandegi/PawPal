// SPDX-License-Identifier: Apache-2.0
namespace PawPal.Engine;

public sealed class SpriteAnimation
{
    private static readonly int[] Idle = [780, 400, 140, 540, 700];
    private static readonly int[] Walk = [105, 105, 105, 105, 105, 105];
    private static readonly int[] Sleep = [900, 650, 400, 650];
    private static readonly int[] Eat = [220, 220, 220];
    private static readonly int[] Greet = [230, 230, 250];
    private Activity current;
    private int frame;
    private double elapsedOnFrame;

    public int Advance(Activity activity, TimeSpan elapsed, bool reducedMotion)
    {
        bool changed = activity != current;
        if (changed || reducedMotion)
        {
            current = activity;
            frame = 0;
            elapsedOnFrame = 0;
            return frame;
        }

        var durations = activity switch
        {
            Activity.Idle => Idle,
            Activity.Walk => Walk,
            Activity.Sleep => Sleep,
            Activity.Eat => Eat,
            Activity.Greet => Greet,
            Activity.Yawn or Activity.Nudge or Activity.Trick or Activity.Groom or Activity.Dream => Eat,
            _ => throw new ArgumentOutOfRangeException(nameof(activity))
        };
        elapsedOnFrame += Math.Clamp(elapsed.TotalMilliseconds, 0, 250);
        while (elapsedOnFrame >= durations[frame])
        {
            elapsedOnFrame -= durations[frame];
            frame = (frame + 1) % durations.Length;
        }

        return frame;
    }
}
