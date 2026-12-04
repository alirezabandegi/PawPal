// SPDX-License-Identifier: Apache-2.0
using PawPal.Core;
using PawPal.Engine;
using PawPal.Infrastructure;
using Xunit;

namespace PawPal.Foundation.Tests;

public sealed class CompanionLifeTests
{
    [Fact]
    public void FullBackupKeepsBothPetsAndSavedRooms()
    {
        var time = DateTimeOffset.UtcNow;
        using var root = new TemporaryFolder();
        var store = new PreferenceStore(root.Path);
        var dog = new PetProfile(Species.Dog, "Milo", Coat.Original, "", new() { Bond = 16 }, new());
        var preferences = new Preferences
        {
            Name = "Luna", OtherPet = dog, GentleCare = true, SharedHabitat = true,
            Life = CompanionRoutines.Remember(new() { ToyPlays = 3, Accessory = Accessory.Bandana }, time, "First feather chase"),
            Reminders = [new(18 * 60, "Feed")], Room = [new(HabitatItem.WindowPerch, 50)],
            Habitats = [new("Desk", "Display 1", new(100, 100, 400, 180), [new(HabitatItem.Cushion, 25)])]
        };
        var file = System.IO.Path.Combine(root.Path, "my-pets.pawpal.json");
        store.Export(file, preferences);
        var restored = store.Import(file);
        Assert.Equal("Luna", restored.Name);
        Assert.Equal(dog.Name, restored.OtherPet?.Name);
        Assert.Equal(dog.Care, restored.OtherPet?.Care);
        Assert.Equal(preferences.Room, restored.Room);
        Assert.Equal(preferences.Life.Memories, restored.Life.Memories);
        Assert.True(restored.GentleCare);
        Assert.Equal("Desk", Assert.Single(restored.Habitats).Name);
        store.Save(restored);
        Assert.Equal("Display 1", Assert.Single(store.Load().Preferences.Habitats).Monitor);
        Assert.Throws<InvalidDataException>(() => store.Import(file + ".missing"));
    }

    [Theory]
    [InlineData(21, false)]
    [InlineData(22, true)]
    [InlineData(6, true)]
    [InlineData(7, false)]
    public void QuietHoursSpanMidnight(int hour, bool expected) =>
        Assert.Equal(expected, CompanionRoutines.IsQuiet(new() { QuietHours = true },
            new DateTimeOffset(2026, 12, 4, hour, 0, 0, TimeSpan.Zero)));

    [Fact]
    public void ToyChaseClampsTheTargetAndHonorsReducedMotion()
    {
        var pet = new Companion(new Random(5));
        var region = new PixelRect(-340, 20, 260, 200);
        var tick = TimeSpan.FromMilliseconds(100);
        pet.Reset();
        var initial = pet.Step(region, 3, tick, true);
        pet.Chase(20000);
        for (int i = 0; i < 10; i++)
            Assert.Equal(initial, pet.Step(region, 3, tick, true));
        for (int i = 0; i < 30 && !pet.Arrived; i++)
            Assert.True(region.Contains(pet.Step(region, 3, tick, false)));
        Assert.True(pet.Arrived);
        Assert.Equal(Activity.Trick, pet.Activity);
    }

    [Fact]
    public void InvalidAccessoriesProfilesAndRoomPositionsAreRejected()
    {
        Assert.False(new Preferences { Life = new() { Accessory = Accessory.Collar } }.IsValid());
        Assert.False(new Preferences { Room = [new(HabitatItem.Cushion, 10), new(HabitatItem.DogBed, 10)] }.IsValid());
        Assert.False(new Preferences { OtherPet = new(Species.Cat, "Luna", Coat.Original, "", new(), new()) }.IsValid());
    }

    [Fact]
    public void BlueprintRoundTripPreservesDepthAndColor()
    {
        using var root = new TemporaryFolder();
        var room = new RoomBlueprint("Desk", 400, 180,
            [new(HabitatItem.DogBed, 25, RoomColor.Lavender, 32), new(HabitatItem.WaterBowl, 25)]);
        var file = System.IO.Path.Combine(root.Path, "room.json");
        RoomBlueprints.Save(file, room);
        var reloaded = RoomBlueprints.Load(file);
        Assert.Equal(room.Items, reloaded.Items);
        Assert.Equal(new PixelRect(186, 148, 56, 28),
            CompanionRoutines.PlaceRoomItem(new PixelRect(100, 100, 400, 180), reloaded.Items[0]));
    }

    [Fact]
    public void LegacyRoomItemKeepsOriginalColorAndFloorDepth()
    {
        var item = System.Text.Json.JsonSerializer.Deserialize<RoomItem>("""{"Item":"Cushion","Position":25}""");
        Assert.Equal(new RoomItem(HabitatItem.Cushion, 25, RoomColor.Original, 100), item);
    }

    private sealed class TemporaryFolder : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory("pawpal-life-").FullName;
        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}
