using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The star of an arena (decision 0072), the "star" object of an arena file (game/data/arenas): a large fixed obstacle that pulls
/// ships as a planet does (<see cref="Planet"/>) and burns what comes near it (<see cref="Burning"/>). It stops shots and bounces ships as an
/// asteroid does; meeting it does no damage of its own, since the heat at the surface does enough. Shots are neither pulled nor burned.
/// </summary>
/// <param name="X">Center, pixels from the arena center, positive to the right (east).</param>
/// <param name="Y">Center, pixels from the arena center, positive down (south).</param>
/// <param name="Radius">Pixels.</param>
public sealed record Star(
    [property: JsonPropertyName("x"), JsonRequired] double X,
    [property: JsonPropertyName("y"), JsonRequired] double Y,
    [property: JsonPropertyName("radius"), JsonRequired] double Radius,
    [property: JsonPropertyName("gravity"), JsonRequired] GravityParameters Gravity,
    [property: JsonPropertyName("heat"), JsonRequired] HeatParameters Heat)
{
    [JsonIgnore]
    public Circle Shape => new(new Vec2(X, Y), Radius);

    /// <summary>The circle within which it burns, the star itself included.</summary>
    [JsonIgnore]
    public Circle HotZone => new(new Vec2(X, Y), Radius + Heat.Reach);

    /// <summary>Damage of a pulse of its heat to a ship whose middle is at the point.</summary>
    public double DamageAt(Vec2 point)
    {
        return Heat.DamageAt((point - Shape.Center).Length - Radius);
    }

    /// <param name="arena">The star must lie wholly inside its wall, and the ship's start outside the heat.</param>
    internal string? Error(ArenaLayout arena)
    {
        return DataChecks.Finite("star.x", X)
            ?? DataChecks.Finite("star.y", Y)
            ?? DataChecks.Positive("star.radius", Radius)
            ?? ObstaclePlacement.Error("star", Shape, arena)
            ?? (Gravity is null ? DataChecks.Missing("star.gravity") : Gravity.Error("star.gravity"))
            ?? (Heat is null ? DataChecks.Missing("star.heat") : Heat.Error("star.heat"))
            ?? ArenaPlacement.HeatError("start", new Circle(arena.ShipStart, 0), this);
    }
}
