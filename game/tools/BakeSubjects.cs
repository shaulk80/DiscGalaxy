using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game.Tools;

/// <summary>What the sprite bake renders, read from game/art/source/subjects.json.</summary>
public sealed record BakeSubjects(IReadOnlyList<HullSubject> Hulls, IReadOnlyList<TextureSubject> Textures)
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static Result<BakeSubjects> Load(string path)
    {
        try
        {
            var subjects = JsonSerializer.Deserialize<BakeSubjects>(File.ReadAllText(path), Options);
            return subjects is null ? Result<BakeSubjects>.Fail($"{path} is empty.") : Result<BakeSubjects>.Ok(subjects);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return Result<BakeSubjects>.Fail($"Cannot read {path}: {exception.Message}");
        }
    }
}
