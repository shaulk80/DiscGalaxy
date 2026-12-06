using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Enemies of one kind in a fight, an entry of a fight's "enemies" list in game/data/fights.json: which kind, how
/// many and where they start, at rest with their noses toward the arena center. Several start in a row across the
/// line to the center, <see cref="Spread"/> apart, centered on (x, y). Every hull must start inside the wall, clear
/// of the asteroids, and must not cover the center, where the player's ship starts.
/// </summary>
/// <param name="Enemy">The id of its kind in game/data/enemies.json.</param>
/// <param name="X">Start (of the row's middle), pixels from the arena center, positive to the right (east).</param>
/// <param name="Y">Start (of the row's middle), pixels from the arena center, positive down (south).</param>
/// <param name="Count">How many; left out, 1.</param>
/// <param name="Spread">Pixels between neighbors in the row; needed when there is more than one.</param>
public sealed record EnemyPlacement(
    [property: JsonPropertyName("enemy"), JsonRequired] string Enemy,
    [property: JsonPropertyName("x"), JsonRequired] double X,
    [property: JsonPropertyName("y"), JsonRequired] double Y,
    [property: JsonPropertyName("count")] int Count = 1,
    [property: JsonPropertyName("spread")] double Spread = 0)
{
    /// <summary>Where each of them starts, along the row.</summary>
    [JsonIgnore]
    public IReadOnlyList<Vec2> Starts
    {
        get
        {
            var middle = new Vec2(X, Y);
            var across = Vec2.FromAngle(middle.Angle + (Math.PI / 2));
            return [.. Enumerable.Range(0, Math.Max(Count, 0)).Select(index => middle + (across * ((index - ((Count - 1) / 2.0)) * Spread)))];
        }
    }

    /// <param name="name">How error messages name this entry, such as "fights[1].enemies[0]".</param>
    internal string? Error(string name, ArenaLayout arena, EnemyCatalog catalog)
    {
        var error = DataChecks.Text($"{name}.enemy", Enemy)
            ?? DataChecks.Finite($"{name}.x", X)
            ?? DataChecks.Finite($"{name}.y", Y)
            ?? DataChecks.AtLeast($"{name}.count", Count, 1)
            ?? (Count > 1 ? DataChecks.Positive($"{name}.spread", Spread) : null);
        if (error is not null)
        {
            return error;
        }

        if (catalog.Find(Enemy) is not { } kind)
        {
            return $"'{name}.enemy' names '{Enemy}', which enemy data does not have.";
        }

        return Starts.Select(start => StartError(name, kind, start, arena)).FirstOrDefault(problem => problem is not null);
    }

    private static string? StartError(string name, EnemyKind kind, Vec2 position, ArenaLayout arena)
    {
        var start = Core.Enemy.Start(kind, position);
        if (position.Length <= start.Shape.Radius)
        {
            return $"'{name}' must not cover the arena center, where the ship starts.";
        }

        return ArenaCollisions.IsClear(start.Motion, kind.HullShape, arena) ? null : $"'{name}' must start inside the wall and clear of the asteroids.";
    }
}
