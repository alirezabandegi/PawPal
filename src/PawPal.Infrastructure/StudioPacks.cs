// SPDX-License-Identifier: Apache-2.0
using System.Text.Json;
using System.Text.Json.Serialization;
using PawPal.Core;

namespace PawPal.Infrastructure;

public static class StudioPacks
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        MaxDepth = 4,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false
    };

    public static StudioPack Load(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length is 0 or > StudioPack.MaxBytes)
            throw new InvalidDataException("A pack must be a JSON file under 8 KiB.");

        byte[] data = new byte[StudioPack.MaxBytes + 1];
        int length = stream.ReadAtLeast(data, data.Length, throwOnEndOfStream: false);
        if (length > StudioPack.MaxBytes)
            throw new InvalidDataException("The pack exceeds 8 KiB.");
        var pack = JsonSerializer.Deserialize<StudioPack>(data.AsSpan(0, length), Options);
        return pack is { } && pack.IsValid() ? pack : throw new InvalidDataException("Invalid PawPal pack.");
    }

    public static void Save(string path, StudioPack pack)
    {
        if (!pack.IsValid())
            throw new InvalidDataException("Invalid PawPal pack.");
        string directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        string temporary = Path.Combine(directory, Path.GetRandomFileName());
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                JsonSerializer.Serialize(stream, pack, Options);
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
