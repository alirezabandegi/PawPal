// SPDX-License-Identifier: Apache-2.0
using PawPal.Core;
using PawPal.Engine;
using PawPal.Infrastructure;
using Xunit;

namespace PawPal.Foundation.Tests;

public sealed class HabitatTests
{
    [Theory]
    [InlineData(HabitatCorner.BottomLeft, -2536, 116)]
    [InlineData(HabitatCorner.BottomRight, -468, 116)]
    [InlineData(HabitatCorner.TopLeft, -2536, -1056)]
    [InlineData(HabitatCorner.TopRight, -468, -1056)]
    public void PresetsUsePhysicalWorkArea(HabitatCorner corner, int left, int top)
    {
        PixelRect work = new(-2560, -1080, 2536, 1440);
        var region = Habitat.Preset(work, corner);
        Assert.Equal(new PixelRect(left, top, 420, 220), region);
        Assert.True(work.Contains(region));
    }

    [Fact]
    public void FitsAfterTaskbarOrDisplayChange()
    {
        PixelRect saved = new(-440, 900, 420, 220);
        PixelRect work = new(-640, 0, 640, 480);
        Assert.Equal(new PixelRect(-440, 260, 420, 220), saved.FitInside(work));
    }

    [Fact]
    public void ReversedMouseDragUsesSameCorners()
    {
        Assert.Equal(new PixelRect(-350, 50, 300, 240), PixelRect.FromCorners(-50, 290, -350, 50));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void EveryFrameStaysInHabitat(int scale)
    {
        PixelRect region = new(-1920, -240, 240, 176);
        var pet = new Companion(new Random(34));
        var repeat = new Companion(new Random(34));
        pet.Reset();
        repeat.Reset();
        var actions = new HashSet<Activity>();
        for (int i = 0; i < 10_000; i++)
        {
            var elapsed = TimeSpan.FromMilliseconds(i % 201);
            var position = pet.Step(region, scale, elapsed, reducedMotion: false);
            Assert.Equal(position, repeat.Step(region, scale, elapsed, reducedMotion: false));
            Assert.Equal(pet.Activity, repeat.Activity);
            Assert.True(region.Contains(position));
            Assert.Equal(Habitat.SpriteSize * scale, position.Width);
            actions.Add(pet.Activity);
        }
        Assert.Equal(3, actions.Count);
    }

    [Fact]
    public void ReducedMotionKeepsPetStill()
    {
        PixelRect region = new(0, 0, 240, 176);
        var pet = new Companion(new Random(4));
        pet.Reset();
        var before = pet.Step(region, 3, TimeSpan.Zero, reducedMotion: true);
        Assert.Equal(before, pet.Step(region, 3, TimeSpan.FromSeconds(60), reducedMotion: true));
    }
}

public sealed class AnimationTests
{
    [Fact]
    public void AdvancementLoopsAndRetainsUnusedTime()
    {
        var animation = new SpriteAnimation();
        Assert.Equal(0, animation.Advance(Activity.Walk, TimeSpan.Zero, false));
        Assert.Equal(2, animation.Advance(Activity.Walk, TimeSpan.FromMilliseconds(225), false));
        Assert.Equal(3, animation.Advance(Activity.Walk, TimeSpan.FromMilliseconds(90), false));
        Assert.Equal(5, animation.Advance(Activity.Walk, TimeSpan.FromMilliseconds(210), false));
        Assert.Equal(0, animation.Advance(Activity.Walk, TimeSpan.FromMilliseconds(105), false));
    }

    [Fact]
    public void ChangingActivityOrReducingMotionResetsFrame()
    {
        var animation = new SpriteAnimation();
        animation.Advance(Activity.Walk, TimeSpan.Zero, false);
        Assert.Equal(2, animation.Advance(Activity.Walk, TimeSpan.FromMilliseconds(225), false));
        Assert.Equal(0, animation.Advance(Activity.Sleep, TimeSpan.FromMilliseconds(210), false));
        Assert.Equal(0, animation.Advance(Activity.Sleep, TimeSpan.FromSeconds(1), true));
    }
}

public sealed class PersistenceTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("pawpal-test-").FullName;
    private static Preferences Example => new()
    {
        Species = Species.Dog, Name = "بیسکویت", Monitor = @"\\.\DISPLAY2", SpriteScale = 1,
        Region = new(-955, -200, 320, 190), Hidden = true, ClickThrough = true, ReducedMotion = true,
        AlwaysOnTop = false
    };

    [Fact]
    public void SettingsRoundTrip()
    {
        var store = new PreferenceStore(directory);
        store.Save(Example);
        Assert.Equal(new LoadResult(Example, null), store.Load());
    }

    [Fact]
    public void CorruptPrimaryRecoversWithoutDiscardingBackup()
    {
        var store = new PreferenceStore(directory);
        var newer = Example with { Name = "Toast" };
        store.Save(Example);
        store.Save(newer);
        var primary = Path.Combine(directory, "preferences.json");
        File.WriteAllText(primary, "{ bad file");
        Assert.Equal(Example, store.Load().Preferences);
        Assert.NotNull(store.Load().Message);
        store.Save(newer);
        Assert.Equal(newer, store.Load().Preferences);
        File.Delete(primary);
        Assert.Equal(Example, store.Load().Preferences);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"Schema\":99,\"Name\":\"Toast\"}")]
    [InlineData("{\"Schema\":1,\"Name\":null}")]
    [InlineData("{\"Schema\":1,\"Species\":42}")]
    [InlineData("{\"Schema\":1,\"SpriteScale\":0}")]
    [InlineData("{\"Schema\":1,\"Region\":{\"X\":0,\"Y\":0,\"Width\":2,\"Height\":4}}")]
    [InlineData("[]")]
    public void RejectsUnsupportedOrMalformedSettings(string contents)
    {
        File.WriteAllText(Path.Combine(directory, "preferences.json"), contents);
        var result = new PreferenceStore(directory).Load();
        Assert.Equal(new Preferences(), result.Preferences);
        Assert.NotNull(result.Message);
    }

    [Fact]
    public void FirstRunDoesNotReportARecovery()
    {
        Assert.Equal(new LoadResult(new Preferences(), null), new PreferenceStore(directory).Load());
    }

    [Fact]
    public void RejectsOversizedPrimary()
    {
        File.WriteAllText(Path.Combine(directory, "preferences.json"), new string(' ', 33 * 1024));
        Assert.NotNull(new PreferenceStore(directory).Load().Message);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);
}
