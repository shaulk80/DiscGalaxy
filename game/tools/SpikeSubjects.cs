using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game.Tools;

/// <summary>Spike of M5: what the sprite bake renders, read from game/art/spike/source/subjects.json.</summary>
public sealed record SpikeSubjects(IReadOnlyList<HullSubject> Hulls, IReadOnlyList<TextureSubject> Textures)
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static Result<SpikeSubjects> Load(string path)
    {
        try
        {
            var subjects = JsonSerializer.Deserialize<SpikeSubjects>(File.ReadAllText(path), Options);
            return subjects is null ? Result<SpikeSubjects>.Fail($"{path} is empty.") : Result<SpikeSubjects>.Ok(subjects);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return Result<SpikeSubjects>.Fail($"Cannot read {path}: {exception.Message}");
        }
    }
}
