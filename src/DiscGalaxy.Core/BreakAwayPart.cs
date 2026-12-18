using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Flying on past the ship after an attack: the "breakAway" part of a phase in game/data/enemies.json (the pirate
/// fighter). The enemy leaves on the side of the ship opposite to the one it came from, around the ship, its gun
/// silent. It succeeds once it is past the ship and <see cref="Distance"/> from it, and misses when its time is up.
/// </summary>
/// <param name="Distance">Pixels from the ship, on its far side, where the break-away is done; it aims twice as far.</param>
/// <param name="Spacing">Within this many pixels of another enemy of its kind, its swarm, it slides sideways off it.</param>
/// <param name="Clearance">Pixels it keeps from asteroids and the ship; its goal keeps it from other kinds of enemy too.</param>
/// <param name="MaxSeconds">The longest it lasts.</param>
public sealed record BreakAwayPart(
    [property: JsonPropertyName("distance"), JsonRequired] double Distance,
    [property: JsonPropertyName("spacing"), JsonRequired] double Spacing,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance,
    [property: JsonPropertyName("maxSeconds"), JsonRequired] double MaxSeconds) : IPhasePart
{
    /// <summary>The side of the ship it comes from.</summary>
    public double Bearing(Enemy enemy, Surroundings around)
    {
        return (enemy.Position - around.Ship.Position).Angle;
    }

    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        var offset = enemy.Position - around.Ship.Position;
        if (offset.Dot(Vec2.FromAngle(enemy.Phase.Bearing)) < 0 && offset.Length > Distance)
        {
            return PhaseOutcome.Success;
        }

        return enemy.Phase.Seconds >= MaxSeconds ? PhaseOutcome.Miss : PhaseOutcome.Going;
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        var beyond = around.Ship.Position - (Vec2.FromAngle(enemy.Phase.Bearing) * (2 * Distance));
        var goal = EnemyPilot.Clear(enemy, Clearance, beyond, around);
        return PassPilot.FlyTo(enemy, goal, PassPilot.ShipAndAsteroids(enemy, around), Clearance, Spacing, around, deltaSeconds);
    }

    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return false;
    }

    public string? Error(string name)
    {
        return DataChecks.Positive($"{name}.distance", Distance)
            ?? DataChecks.NonNegative($"{name}.spacing", Spacing)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance)
            ?? DataChecks.Positive($"{name}.maxSeconds", MaxSeconds);
    }
}
