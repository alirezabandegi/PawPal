// SPDX-License-Identifier: Apache-2.0
using System.Text.Json;
using PawPal.Core;

namespace PawPal.Infrastructure;

public sealed class PreferenceStore(string directory)
{
    private const int MaxFileBytes = 32 * 1024;
    private string SavePath => Path.Combine(directory, "preferences.json");
    private string BackupPath => SavePath + ".bak";
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, MaxDepth = 12 };

    public LoadResult Load()
    {
        if (Read(SavePath) is { } primary)
            return new(primary, null);
        if (Read(BackupPath) is { } backup)
            return new(backup, "PawPal restored your last readable backup.");
        if (File.Exists(SavePath) || File.Exists(BackupPath))
            return new(new(), "PawPal could not read the previous settings or backup. Default settings are active.");
        return new(new(), null);
    }

    public Preferences Import(string path) => Read(path)
        ?? throw new InvalidDataException("This is not a readable PawPal backup.");

    public void Export(string path, Preferences preferences) => Write(path, preferences, backup: null);

    public void Save(Preferences preferences) => Write(SavePath, preferences, BackupPath);

    private static void Write(string path, Preferences preferences, string? backup)
    {
        if (!preferences.IsValid())
            throw new ArgumentException("Invalid preferences.", nameof(preferences));

        string directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(directory);
        string temporary = Path.Combine(directory, Path.GetRandomFileName());
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, preferences, Options);
                if (stream.Length > MaxFileBytes)
                    throw new IOException("The PawPal save exceeds the supported size.");
                stream.Flush(flushToDisk: true);
            }

            if (File.Exists(path))
            {
                // A damaged primary must never overwrite the last readable backup.
                File.Replace(temporary, path, backup is not null && Read(path) is not null ? backup : null);
            }
            else
            {
                File.Move(temporary, path);
            }
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static Preferences? Read(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            if (stream.Length is 0 or > MaxFileBytes)
                return null;
            using var document = JsonDocument.Parse(stream, new() { MaxDepth = Options.MaxDepth });
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty(nameof(Preferences.Schema), out var schema)
                || schema.ValueKind != JsonValueKind.Number
                || !schema.TryGetInt32(out int version) || version != Preferences.CurrentSchema)
                return null;

            var settings = document.RootElement.Deserialize<Preferences>(Options);
            return settings is not null && settings.IsValid() ? settings : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }
}

public sealed record LoadResult(Preferences Preferences, string? Message);
