using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>One asteroid of the arena: a fixed round obstacle. An entry of the "asteroids" list of an arena file (game/data/arenas).</summary>
/// <param name="X">Center, pixels from the arena center, positive to the right (east).</param>
/// <param name="Y">Center, pixels from the arena center, positive down (south).</param>
/// <param name="Radius">Pixels.</param>
public sealed record Asteroid(
    [property: JsonPropertyName("x"), JsonRequired] double X,
    [property: JsonPropertyName("y"), JsonRequired] double Y,
    [property: JsonPropertyName("radius"), JsonRequired] double Radius)
{
    [JsonIgnore]
    public Circle Shape => new(new Vec2(X, Y), Radius);

    /// <param name="name">How error messages name this entry, such as "asteroids[2]".</param>
    /// <param name="arenaRadius">The asteroid must lie wholly inside the arena.</param>
    internal string? Error(string name, double arenaRadius)
    {
        return DataChecks.Finite($"{name}.x", X)
            ?? DataChecks.Finite($"{name}.y", Y)
            ?? DataChecks.Positive($"{name}.radius", Radius)
            ?? PlacementError(name, arenaRadius);
    }

    private string? PlacementError(string name, double arenaRadius)
    {
        var distance = Shape.Center.Length;
        if (distance + Radius > arenaRadius)
        {
            return $"'{name}' must lie wholly inside the arena ('radius').";
        }

        if (distance <= Radius)
        {
            return $"'{name}' must not cover the arena center, where the ship starts.";
        }

        return null;
    }
}
