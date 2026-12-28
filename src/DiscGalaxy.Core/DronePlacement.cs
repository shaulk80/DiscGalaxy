using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One practice drone, an entry of the "drones" list of an arena file (game/data/arenas): a round target with hull points
/// that holds still or patrols a lane. With a gun it is a practice turret that shoots at the player. Its lane must stay inside the arena, clear of the
/// asteroids and of the arena center, where the ship starts.
/// </summary>
/// <param name="X">Start, pixels from the arena center, positive to the right (east).</param>
/// <param name="Y">Start, pixels from the arena center, positive down (south).</param>
/// <param name="Radius">Pixels; rounds that reach this circle hit.</param>
/// <param name="Hull">Hull points; the drone breaks up when they are gone.</param>
/// <param name="Patrol">The lane it drifts along; left out, the drone holds still.</param>
/// <param name="Gun">Its gun; left out, the drone does not shoot.</param>
public sealed record DronePlacement(
    [property: JsonPropertyName("x"), JsonRequired] double X,
    [property: JsonPropertyName("y"), JsonRequired] double Y,
    [property: JsonPropertyName("radius"), JsonRequired] double Radius,
    [property: JsonPropertyName("hull"), JsonRequired] double Hull,
    [property: JsonPropertyName("patrol")] DronePatrol? Patrol = null,
    [property: JsonPropertyName("gun")] GunParameters? Gun = null)
{
    [JsonIgnore]
    public Vec2 Start => new(X, Y);

    /// <summary>The stretch the drone covers: from its start to the far end of its patrol, or just its start.</summary>
    [JsonIgnore]
    public Segment Lane => new(Start, Start + (Patrol?.Reach ?? Vec2.Zero));

    public Vec2 PositionAt(double seconds)
    {
        return Patrol is null ? Start : Start + Patrol.OffsetAt(seconds);
    }

    public Vec2 VelocityAt(double seconds)
    {
        return Patrol?.VelocityAt(seconds) ?? Vec2.Zero;
    }

    /// <param name="name">How error messages name this entry, such as "drones[1]".</param>
    internal string? Error(string name, ArenaLayout arena)
    {
        return DataChecks.Finite($"{name}.x", X)
            ?? DataChecks.Finite($"{name}.y", Y)
            ?? DataChecks.Positive($"{name}.radius", Radius)
            ?? DataChecks.Positive($"{name}.hull", Hull)
            ?? Patrol?.Error($"{name}.patrol")
            ?? Gun?.Error($"{name}.gun")
            ?? LaneError(name, arena);
    }

    private string? LaneError(string name, ArenaLayout arena)
    {
        // The arena is round, so the lane is inside when both its ends are.
        if (Math.Max(Lane.From.Length, Lane.To.Length) + Radius > arena.Radius)
        {
            return $"'{name}' must stay wholly inside the arena ('radius').";
        }

        if (Lane.NearestPoint(Vec2.Zero).Length <= Radius)
        {
            return $"'{name}' must not cover the arena center, where the ship starts.";
        }

        var blocking = arena.Asteroids.FirstOrDefault(asteroid => Touches(asteroid.Shape));
        return blocking is null ? null : $"'{name}' must keep clear of the asteroid at ({blocking.X}, {blocking.Y}).";
    }

    private bool Touches(Circle asteroid)
    {
        return (Lane.NearestPoint(asteroid.Center) - asteroid.Center).Length <= asteroid.Radius + Radius;
    }
}
