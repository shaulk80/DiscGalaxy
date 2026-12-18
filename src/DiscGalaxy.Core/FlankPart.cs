using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Swinging out to a side of the ship: the "flank" part of a phase in game/data/enemies.json (the pirate fighter). The
/// enemy flies around the ship, its gun silent, to a point on its own bearing: a swarm spreads its bearings evenly
/// around the ship, an enemy alone takes the one straight behind it (<see cref="Swarm.Bearing"/>). It succeeds within
/// <see cref="ArriveRadius"/> of the point, and misses when its time is up.
/// </summary>
/// <param name="Distance">Pixels from the ship to the point on the bearing.</param>
/// <param name="ArriveRadius">The point counts as reached within this.</param>
/// <param name="Spacing">Within this many pixels of another enemy of its kind, its swarm, it slides sideways off it.</param>
/// <param name="Clearance">Pixels it keeps from asteroids and the ship; its goal keeps it from other kinds of enemy too.</param>
/// <param name="MaxSeconds">The longest it lasts.</param>
public sealed record FlankPart(
    [property: JsonPropertyName("distance"), JsonRequired] double Distance,
    [property: JsonPropertyName("arriveRadius"), JsonRequired] double ArriveRadius,
    [property: JsonPropertyName("spacing"), JsonRequired] double Spacing,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance,
    [property: JsonPropertyName("maxSeconds"), JsonRequired] double MaxSeconds) : IPhasePart
{
    /// <summary>The side of the ship it flies to.</summary>
    public double Bearing(Enemy enemy, Surroundings around)
    {
        return Swarm.Bearing(enemy, around);
    }

    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        if ((Goal(enemy, around) - enemy.Position).Length <= ArriveRadius)
        {
            return PhaseOutcome.Success;
        }

        return enemy.Phase.Seconds >= MaxSeconds ? PhaseOutcome.Miss : PhaseOutcome.Going;
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return PassPilot.FlyTo(enemy, Goal(enemy, around), PassPilot.ShipAndAsteroids(enemy, around), Clearance, Spacing, around, deltaSeconds);
    }

    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return false;
    }

    public string? Error(string name)
    {
        return DataChecks.Positive($"{name}.distance", Distance)
            ?? DataChecks.Positive($"{name}.arriveRadius", ArriveRadius)
            ?? DataChecks.NonNegative($"{name}.spacing", Spacing)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance)
            ?? DataChecks.Positive($"{name}.maxSeconds", MaxSeconds);
    }

    /// <summary>The point on its bearing, kept inside the wall and off the asteroids and other kinds of enemy.</summary>
    private Vec2 Goal(Enemy enemy, Surroundings around)
    {
        var point = around.Ship.Position + (Vec2.FromAngle(enemy.Phase.Bearing) * Distance);
        return EnemyPilot.Clear(enemy, Clearance, point, around);
    }
}
