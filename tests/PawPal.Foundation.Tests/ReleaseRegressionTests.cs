// SPDX-License-Identifier: Apache-2.0
using PawPal.Core;
using PawPal.Engine;
using PawPal.Infrastructure;
using Xunit;

namespace PawPal.Foundation.Tests;

public sealed class ReleaseRegressionTests : IDisposable
{
    private static readonly DateTimeOffset Current = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
    private readonly string directory = Directory.CreateTempSubdirectory("pawpal-qa-").FullName;

    [Fact]
    public void FoundationSaveKeepsDesktopSettingsAndGetsValidCareDefaults()
    {
        File.WriteAllText(Path.Combine(directory, "preferences.json"), """
            {"Schema":1,"Species":"Dog","Name":"Biscuit","Monitor":"DISPLAY2",
             "Region":{"X":-550,"Y":60,"Width":280,"Height":180},"SpriteScale":3,
             "AlwaysOnTop":false,"ClickThrough":true,"ReducedMotion":true,"Hidden":false}
            """);
        var loaded = new PreferenceStore(directory).Load();
        Assert.Null(loaded.Message);
        Assert.Equal(new PixelRect(-550, 60, 280, 180), loaded.Preferences.Region);
        Assert.Equal("Biscuit", loaded.Preferences.Name);
        Assert.True(loaded.Preferences.ReducedMotion);
        Assert.True(loaded.Preferences.ClickThrough);
        Assert.Equal(new CareState(), loaded.Preferences.Care);
    }

    [Fact]
    public void CareJournalRoundTripsAsValues()
    {
        var store = new PreferenceStore(directory);
        var state = new CareState { UpdatedAt = Current, Favorite = CareMoment.Fed };
        for (int count = 0; count < 20; count++)
            state = Care.Interact(state, CareAction.Feed, Current.AddMinutes(count)).State;
        Assert.Equal(12, state.Journal.Length);
        Assert.Equal(40, state.Bond);
        var settings = new Preferences { Name = "Toast", Care = state, Theme = Theme.HighContrast, Coat = Coat.Silver };
        store.Save(settings);
        Assert.Equal(settings, store.Load().Preferences);
        Assert.Equal(settings.GetHashCode(), store.Load().Preferences.GetHashCode());
    }

    [Fact]
    public void DelayedCareClampsNeedsAndBackwardClocksDoNotSubtract()
    {
        var earlier = new CareState { UpdatedAt = Current };
        var later = Care.Advance(earlier, Current.AddDays(10));
        Assert.Equal(0, later.Fullness);
        Assert.Equal(0, later.Fun);
        Assert.Equal(0, later.Energy);
        Assert.Equal(earlier.Fullness, Care.Advance(earlier, Current.AddDays(-1)).Fullness);
        Assert.Equal(Mood.Hungry, Care.GetMood(later));
        var afterFeed = Care.Interact(later, CareAction.Feed, later.UpdatedAt).State;
        Assert.Equal(35, afterFeed.Fullness);
        Assert.Equal(Mood.Sleepy, Care.GetMood(afterFeed));
        Assert.Equal(afterFeed.Journal, Care.Interact(afterFeed, CareAction.Play, afterFeed.UpdatedAt).State.Journal);
    }

    [Theory]
    [InlineData(HabitatItem.Cushion)]
    [InlineData(HabitatItem.ToyBasket)]
    public void PetNeverOverlapsHabitatFurniture(HabitatItem furnishing)
    {
        var region = new PixelRect(-240, 0, 240, 176);
        var item = HabitatInventory.PlaceItem(region, furnishing)!.Value;
        var companion = new Companion(new Random(5));
        companion.Reset();
        for (int frame = 0; frame < 600; frame++)
        {
            var pet = companion.Step(region, 3, TimeSpan.FromMilliseconds(75), false, furnishing);
            Assert.True(pet.Right <= item.X);
            Assert.True(region.Contains(pet));
        }
    }

    [Theory]
    [InlineData(Activity.Eat)]
    [InlineData(Activity.Greet)]
    public void CareReactionFramesRespectReducedMotionAndRecover(Activity reaction)
    {
        var sequence = new SpriteAnimation();
        Assert.Equal(0, sequence.Advance(reaction, TimeSpan.Zero, false));
        Assert.Equal(1, sequence.Advance(reaction, TimeSpan.FromMilliseconds(245), false));
        Assert.Equal(0, sequence.Advance(reaction, TimeSpan.FromMilliseconds(245), true));
        Assert.Equal(1, sequence.Advance(reaction, TimeSpan.FromMilliseconds(245), false));

        var pet = new Companion(new Random(6));
        pet.React(reaction);
        var region = new PixelRect(0, 0, 240, 176);
        for (int frame = 0; frame < 8; frame++)
            Assert.Equal(region.X, pet.Step(region, 2, TimeSpan.FromMilliseconds(250), true).X);
        Assert.Equal(Activity.Idle, pet.Activity);
    }

    [Fact]
    public void StudioPackRoundTripsWithoutPrivateData()
    {
        var path = Path.Combine(directory, "pack.json");
        var pack = new StudioPack
        {
            Format = 1, Coat = Coat.Cocoa, Personality = Temperament.Gentle,
            Furniture = HabitatItem.Cushion, Greeting = "Hei, tervetuloa!"
        };
        StudioPacks.Save(path, pack);
        Assert.Equal(pack, StudioPacks.Load(path));
        var updated = pack with { Coat = Coat.Silver };
        StudioPacks.Save(path, updated);
        Assert.Equal(updated, StudioPacks.Load(path));
    }

    [Theory]
    [InlineData("""{"Format":1,"Format":1}""")]
    [InlineData("""{"Format":1,"Script":"launch.exe"}""")]
    [InlineData("""{"Format":1,"Coat":99}""")]
    [InlineData("""{"Format":1,"Greeting":"hello\nworld"}""")]
    [InlineData("""{"Format":2}""")]
    public void RejectsUnsupportedOrInvalidPacks(string data)
    {
        var path = Path.Combine(directory, "pack.json");
        File.WriteAllText(path, data);
        Assert.ThrowsAny<Exception>(() => StudioPacks.Load(path));
    }

    [Fact]
    public void RejectsOversizedPack()
    {
        var path = Path.Combine(directory, "pack.json");
        File.WriteAllText(path, new string(' ', StudioPack.MaxBytes + 1));
        Assert.Throws<InvalidDataException>(() => StudioPacks.Load(path));
    }

    [Fact]
    public void FocusTimerUsesMonotonicTime()
    {
        var time = new ControlledTime();
        var timer = new FocusTimer(time);
        Assert.False(timer.IsRunning);
        timer.Start();
        time.Timestamp += (long)TimeSpan.FromMinutes(10).TotalSeconds;
        Assert.Equal(TimeSpan.FromMinutes(15), timer.Remaining);
        time.Timestamp += (long)TimeSpan.FromMinutes(20).TotalSeconds;
        Assert.Equal(TimeSpan.Zero, timer.Remaining);
        timer.Stop();
        Assert.False(timer.IsRunning);
    }

    private sealed class ControlledTime : TimeProvider
    {
        public long Timestamp { get; set; }
        public override long TimestampFrequency => 1;
        public override long GetTimestamp() => Timestamp;
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);
}
