using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The planet of an arena (decision 0070), the "planet" object of an arena file (game/data/arenas): a large fixed obstacle
/// that pulls the player's ship and the enemies toward it and hurts them when they fly in fast (<see cref="PlanetLanding"/>). It stops shots and bounces
/// ships as an asteroid does; shots are not pulled.
/// </summary>
/// <param name="X">Center, pixels from the arena center, positive to the right (east).</param>
/// <param name="Y">Center, pixels from the arena center, positive down (south).</param>
/// <param name="Radius">Pixels.</param>
public sealed record Planet(
    [property: JsonPropertyName("x"), JsonRequired] double X,
    [property: JsonPropertyName("y"), JsonRequired] double Y,
    [property: JsonPropertyName("radius"), JsonRequired] double Radius,
    [property: JsonPropertyName("gravity"), JsonRequired] GravityParameters Gravity,
    [property: JsonPropertyName("impact"), JsonRequired] ImpactParameters Impact)
{
    [JsonIgnore]
    public Circle Shape => new(new Vec2(X, Y), Radius);

    /// <summary>What its gravity does to a ship at the point.</summary>
    public Pull PullAt(Vec2 point)
    {
        return Gravity.PullAt(point, Shape);
    }

    /// <param name="arenaRadius">The planet must lie wholly inside the arena.</param>
    internal string? Error(double arenaRadius)
    {
        return DataChecks.Finite("planet.x", X)
            ?? DataChecks.Finite("planet.y", Y)
            ?? DataChecks.Positive("planet.radius", Radius)
            ?? ObstaclePlacement.Error("planet", Shape, arenaRadius)
            ?? (Gravity is null ? DataChecks.Missing("planet.gravity") : Gravity.Error("planet.gravity"))
            ?? (Impact is null ? DataChecks.Missing("planet.impact") : Impact.Error("planet.impact"));
    }
}
