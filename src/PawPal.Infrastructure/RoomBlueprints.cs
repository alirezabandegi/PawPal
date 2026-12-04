// SPDX-License-Identifier: Apache-2.0
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using PawPal.Core;

namespace PawPal.Infrastructure;

public static class RoomBlueprints
{
    private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
    {
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        MaxDepth = 5
    };

    public static void Save(string path, RoomBlueprint blueprint)
    {
        if (!blueprint.IsValid())
        {
            throw new InvalidDataException("Invalid room blueprint.");
        }
        File.WriteAllText(path, JsonSerializer.Serialize(blueprint, Options));
    }

    public static RoomBlueprint Load(string path)
    {
        using FileStream fileStream = File.OpenRead(path);
        long length = fileStream.Length;
        if ((length > 8192 || length == 0L) ? true : false)
        {
            throw new InvalidDataException("Invalid room blueprint size.");
        }
        RoomBlueprint? roomBlueprint = JsonSerializer.Deserialize<RoomBlueprint>(fileStream, Options);
        if (roomBlueprint is null || !roomBlueprint.IsValid())
        {
            throw new InvalidDataException("Invalid room blueprint.");
        }
        return roomBlueprint;
    }
}
