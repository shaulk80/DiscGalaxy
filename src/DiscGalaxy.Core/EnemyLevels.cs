using System.Text.Json;

namespace DiscGalaxy.Core;

/// <summary>
/// An enemy at each difficulty level (decision 0042). Its entry in game/data/enemies.json holds its values at Easy; its
/// "levels" object holds, under "normal" and "hard", only the values that differ there, laid out as in the enemy itself
/// (<see cref="LevelChanges"/>). Each level starts from the enemy's own values, not from the level below it.
/// </summary>
internal static class EnemyLevels
{
    /// <summary>What an enemy keeps at every level: who it is, its hull, and what it costs a random fight, so a seed draws the same fight at each.</summary>
    private static readonly string[] Kept = ["id", "name", "hull", "hullPoints", "cost", "levels"];

    /// <summary>The enemy with the level's changes in place of its own values, checked like the enemy itself; its own values when the level changes none.</summary>
    /// <param name="name">How error messages name the enemy, such as "enemies[0]".</param>
    public static Result<EnemyKind> At(EnemyKind kind, Difficulty difficulty, string name)
    {
        var own = kind with { Levels = null };
        if (kind.Levels is null || !kind.Levels.TryGetValue(Key(difficulty), out var changes))
        {
            return Result<EnemyKind>.Ok(own);
        }

        return Changed(own, changes, $"{name}.levels.{Key(difficulty)}");
    }

    /// <summary>The check of every level of the enemy: an error message, or null when all are usable.</summary>
    public static string? Error(EnemyKind kind, string name)
    {
        if (kind.Levels is null)
        {
            return null;
        }

        Difficulty[] levels = [Difficulty.Normal, Difficulty.Hard];
        var unknown = kind.Levels.Keys.FirstOrDefault(key => levels.All(level => Key(level) != key));
        if (unknown is not null)
        {
            return $"'{name}.levels' names '{unknown}', which is not a level with values of its own ({string.Join(", ", levels.Select(Key))}).";
        }

        return levels.Select(level => At(kind, level, name).Error).FirstOrDefault(error => error is not null);
    }

    private static Result<EnemyKind> Changed(EnemyKind own, JsonElement changes, string name)
    {
        // Written out, the enemy lists every value it can have, left-out ones too, so a misspelled change is found.
        var values = JsonSerializer.SerializeToNode(own)!.AsObject();
        var error = KeptError(changes, name) ?? LevelChanges.Apply(values, changes, name);
        if (error is not null)
        {
            return Result<EnemyKind>.Fail(error);
        }

        try
        {
            var changed = values.Deserialize<EnemyKind>()!;
            return changed.Error(name) is { } problem ? Result<EnemyKind>.Fail(problem) : Result<EnemyKind>.Ok(changed);
        }
        catch (JsonException exception)
        {
            return Result<EnemyKind>.Fail($"'{name}' has a value of the wrong kind: {exception.Message}");
        }
    }

    private static string? KeptError(JsonElement changes, string name)
    {
        if (changes.ValueKind != JsonValueKind.Object)
        {
            return DataChecks.Missing(name);
        }

        var kept = Kept.FirstOrDefault(key => changes.TryGetProperty(key, out _));
        return kept is null ? null : $"'{name}.{kept}' must be left out: it is the same at every level.";
    }

    /// <summary>The level's name in the data: "normal", "hard".</summary>
    private static string Key(Difficulty difficulty)
    {
        return difficulty.ToString().ToLowerInvariant();
    }
}
