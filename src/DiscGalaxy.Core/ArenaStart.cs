using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Where the player's ship starts in an arena whose center is taken, such as by a star (decision 0072): the "start" object of an
/// arena file (game/data/arenas). The places that game/data/fights.json gives the enemies are meant for a ship in the center, so in
/// such an arena every group of enemies is drawn around the ship instead (<see cref="GroupPlacer"/>), by these distances also in a
/// random and in the custom fight.
/// </summary>
/// <param name="X">The ship's start, pixels from the arena center, positive to the right (east).</param>
/// <param name="Y">The ship's start, pixels from the arena center, positive down (south).</param>
/// <param name="Nearest">The least distance, in pixels, from the ship to a group's middle.</param>
/// <param name="Farthest">The greatest distance from the ship to a group's middle.</param>
/// <param name="Apart">The least distance, in pixels, between the starts of two groups.</param>
public sealed record ArenaStart(
    [property: JsonPropertyName("x"), JsonRequired] double X,
    [property: JsonPropertyName("y"), JsonRequired] double Y,
    [property: JsonPropertyName("nearest"), JsonRequired] double Nearest,
    [property: JsonPropertyName("farthest"), JsonRequired] double Farthest,
    [property: JsonPropertyName("apart"), JsonRequired] double Apart) : IGroupStarts
{
    [JsonIgnore]
    public Vec2 Place => new(X, Y);

    /// <param name="arenaRadius">The start must lie inside the wall.</param>
    internal string? Error(double arenaRadius)
    {
        return DataChecks.Finite("start.x", X)
            ?? DataChecks.Finite("start.y", Y)
            ?? (Place.Length < arenaRadius ? null : "'start' must lie inside the arena ('radius').")
            ?? DataChecks.Positive("start.nearest", Nearest)
            ?? DataChecks.AtLeast("start.farthest", Farthest, Nearest)
            ?? DataChecks.NonNegative("start.apart", Apart);
    }
}
