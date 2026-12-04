// SPDX-License-Identifier: Apache-2.0
namespace PawPal.Engine;

public sealed class FocusTimer(TimeProvider clock)
{
    private long? started;

    public static TimeSpan Duration { get; } = TimeSpan.FromMinutes(25);
    public bool IsRunning => started.HasValue;
    public TimeSpan Remaining => started is { } time
        ? TimeSpan.FromTicks(Math.Max(0, (Duration - clock.GetElapsedTime(time)).Ticks))
        : TimeSpan.Zero;

    public void Start() => started = clock.GetTimestamp();
    public void Stop() => started = null;
}
