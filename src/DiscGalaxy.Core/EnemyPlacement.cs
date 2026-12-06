using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One enemy of a fight, an entry of a fight's "enemies" list in game/data/fights.json: which kind and where it
/// starts, at rest with its nose toward the arena center. Its hull must start inside the wall, clear of the
/// asteroids, and must not cover the center, where the player's ship starts.
/// </summary>
/// <param name="Enemy">The id of its kind in game/data/enemies.json.</param>
/// <param name="X">Start, pixels from the arena center, positive to the right (east).</param>
/// <param name="Y">Start, pixels from the arena center, positive down (south).</param>
public sealed record EnemyPlacement(
    [property: JsonPropertyName("enemy"), JsonRequired] string Enemy,
    [property: JsonPropertyName("x"), JsonRequired] double X,
    [property: JsonPropertyName("y"), JsonRequired] double Y)
{
    [JsonIgnore]
    public Vec2 Start => new(X, Y);

    /// <param name="name">How error messages name this entry, such as "fights[1].enemies[0]".</param>
    internal string? Error(string name, ArenaLayout arena, EnemyCatalog catalog)
    {
        var error = DataChecks.Text($"{name}.enemy", Enemy)
            ?? DataChecks.Finite($"{name}.x", X)
            ?? DataChecks.Finite($"{name}.y", Y);
        if (error is not null)
        {
            return error;
        }

        if (catalog.Find(Enemy) is not { } kind)
        {
            return $"'{name}.enemy' names '{Enemy}', which enemy data does not have.";
        }

        var start = Core.Enemy.Start(kind, Start);
        if (Start.Length <= start.Shape.Radius)
        {
            return $"'{name}' must not cover the arena center, where the ship starts.";
        }

        return ArenaCollisions.IsClear(start.Motion, kind.HullShape, arena) ? null : $"'{name}' must start inside the wall and clear of the asteroids.";
    }
}
