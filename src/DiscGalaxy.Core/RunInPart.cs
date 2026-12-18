using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// An attack run: the "runIn" part of a phase in game/data/enemies.json (the pirate fighter). The enemy flies at the
/// player's ship with its nose on the lead point (<see cref="EnemyPilot.LeadPoint"/>) and fires one burst. The run
/// succeeds after the burst; it misses when the enemy comes nearer than <see cref="BreakDistance"/> or its time is up
/// without one. It never ends during a wind-up or a burst.
/// </summary>
/// <param name="FireCone">Radians the lead point may be off the nose for a wind-up to start (half the cone).</param>
/// <param name="BreakDistance">The run breaks off nearer to the ship than this.</param>
/// <param name="Spacing">Within this many pixels of another enemy of its kind, its swarm, it slides sideways off it.</param>
/// <param name="Clearance">Pixels it keeps from asteroids.</param>
/// <param name="MaxSeconds">The longest the run lasts.</param>
public sealed record RunInPart(
    [property: JsonPropertyName("fireCone"), JsonRequired] double FireCone,
    [property: JsonPropertyName("breakDistance"), JsonRequired] double BreakDistance,
    [property: JsonPropertyName("spacing"), JsonRequired] double Spacing,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance,
    [property: JsonPropertyName("maxSeconds"), JsonRequired] double MaxSeconds) : IPhasePart
{
    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        if (enemy.Gun.Firing || enemy.Gun.WindUp != 0)
        {
            return PhaseOutcome.Going;
        }

        if (enemy.Phase.Fired)
        {
            return PhaseOutcome.Success;
        }

        var near = (enemy.Position - around.Ship.Position).Length < BreakDistance;
        return near || enemy.Phase.Seconds >= MaxSeconds ? PhaseOutcome.Miss : PhaseOutcome.Going;
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return PassPilot.FlyTo(enemy, EnemyPilot.LeadPoint(enemy, around.Ship), EnemyPilot.Obstacles(enemy, around), Clearance, Spacing, around, deltaSeconds);
    }

    /// <summary>With the ship in range and the lead point within the fire cone.</summary>
    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return EnemyPilot.Aims(enemy, ship, FireCone);
    }

    public string? Error(string name)
    {
        return DataChecks.Positive($"{name}.fireCone", FireCone)
            ?? DataChecks.Positive($"{name}.breakDistance", BreakDistance)
            ?? DataChecks.NonNegative($"{name}.spacing", Spacing)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance)
            ?? DataChecks.Positive($"{name}.maxSeconds", MaxSeconds);
    }
}
