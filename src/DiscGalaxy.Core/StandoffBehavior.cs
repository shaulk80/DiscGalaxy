using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Holding off at a middle distance: the "standoff" object of an enemy's entry in game/data/enemies.json (the Brakk
/// gunship). It keeps its nose on the lead point, closes in while the ship is farther than
/// <see cref="KeepDistance"/> and brakes nearer, steering around asteroids and other enemies (<see cref="StandoffPilot"/>). Its gun
/// winds up whenever the ship is within range and the lead point within the fire cone. Its turn rate (its flight
/// values) decides how fast a ship circling it reaches its flanks.
/// </summary>
/// <param name="FireCone">Radians the lead point may be off the nose for a wind-up to start (half the cone).</param>
/// <param name="KeepDistance">Pixels from the ship it closes in to, and stops at.</param>
/// <param name="Clearance">Pixels it keeps from asteroids and other enemies.</param>
public sealed record StandoffBehavior(
    [property: JsonPropertyName("fireCone"), JsonRequired] double FireCone,
    [property: JsonPropertyName("keepDistance"), JsonRequired] double KeepDistance,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance) : IEnemyBehavior
{
    /// <summary>A standoff has no state of its own to move on.</summary>
    public Enemy Advanced(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return enemy;
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return StandoffPilot.Steer(enemy, this, around, deltaSeconds);
    }

    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return EnemyPilot.Aims(enemy, ship, FireCone);
    }

    /// <param name="name">How error messages name this object, such as "enemies[1].standoff".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.fireCone", FireCone)
            ?? DataChecks.Positive($"{name}.keepDistance", KeepDistance)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance);
    }
}
