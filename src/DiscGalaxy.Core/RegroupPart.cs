using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Gathering with the swarm (<see cref="Swarm"/>) behind the ship: the "regroup" part of a phase in
/// game/data/enemies.json (the pirate fighter). The enemy holds at the gathering point (<see cref="PassPilot.GatherAt"/>),
/// its gun silent, until the whole swarm is in this phase. It succeeds when all are within <see cref="ArriveRadius"/>
/// of the point, and misses when the last to begin the phase has waited <see cref="WaitSeconds"/>. Every member reads
/// the same targets, so they all leave in the same step. With <see cref="Scatter"/> it dashes apart from a missile
/// locked on one of the swarm, then gathers again; the wait goes on meanwhile, so missiles cannot hold the swarm back.
/// </summary>
/// <param name="Distance">Pixels behind the ship (against its nose) to the gathering point.</param>
/// <param name="ArriveRadius">The swarm is gathered when all are this near the gathering point.</param>
/// <param name="Spacing">Within this many pixels of another enemy of its kind, its swarm, it slides sideways off it.</param>
/// <param name="Clearance">Pixels it keeps from asteroids and the ship; the gathering point keeps it from other kinds of enemy too.</param>
/// <param name="WaitSeconds">How long the swarm waits for its last one to reach the gathering point.</param>
/// <param name="Scatter">How it scatters from a missile; left out, it does not.</param>
public sealed record RegroupPart(
    [property: JsonPropertyName("distance"), JsonRequired] double Distance,
    [property: JsonPropertyName("arriveRadius"), JsonRequired] double ArriveRadius,
    [property: JsonPropertyName("spacing"), JsonRequired] double Spacing,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance,
    [property: JsonPropertyName("waitSeconds"), JsonRequired] double WaitSeconds,
    [property: JsonPropertyName("scatter")] ScatterParameters? Scatter = null) : IPhasePart
{
    /// <summary>Notes too where it dashes, while it scatters.</summary>
    public PhaseState Counted(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return enemy.Phase with { Seconds = enemy.Phase.Seconds + deltaSeconds, Scatter = ScatterBearing(enemy, around) };
    }

    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        var swarm = Swarm.Members(enemy, around).ToList();
        if (swarm.Any(mate => mate.Phase.Index != enemy.Phase.Index))
        {
            return PhaseOutcome.Going;
        }

        var point = GatheringPoint(enemy, around);
        if (swarm.All(mate => (mate.Position - point).Length <= ArriveRadius))
        {
            return PhaseOutcome.Success;
        }

        return swarm.Min(mate => mate.Phase.Seconds) >= WaitSeconds ? PhaseOutcome.Miss : PhaseOutcome.Going;
    }

    /// <summary>The distance behind the ship, against its nose, kept inside the wall and off the asteroids and other kinds of enemy.</summary>
    public Vec2 GatheringPoint(Enemy enemy, Surroundings around)
    {
        var behind = Vec2.FromAngle(around.Ship.Heading + Math.PI) * Distance;
        return EnemyPilot.Clear(enemy, Clearance, around.Ship.Position + behind, around);
    }

    /// <summary>The dash apart, while it scatters.</summary>
    public ShipState Kicked(Enemy enemy, Surroundings around)
    {
        if (Scatter is not { } scatter || enemy.Phase.Scatter is not { } bearing)
        {
            return enemy.Motion;
        }

        return ShipMotion.Lunge(enemy.Motion, enemy.Position + Vec2.FromAngle(bearing), scatter.Speed);
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        if (enemy.Phase.Scatter is { } bearing)
        {
            return PassPilot.ScatterOn(enemy, bearing);
        }

        return PassPilot.GatherAt(enemy, GatheringPoint(enemy, around), ArriveRadius, Clearance, Spacing, around, deltaSeconds);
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
            ?? DataChecks.Positive($"{name}.waitSeconds", WaitSeconds)
            ?? Scatter?.Error($"{name}.scatter");
    }

    /// <summary>Where it dashes from a missile noticed now: on where it already dashes, so it does not jump back as the swarm moves; null without a missile.</summary>
    private double? ScatterBearing(Enemy enemy, Surroundings around)
    {
        if (MissileWatch.AtSwarm(enemy, around, Scatter?.MissileReaction) is not { } missile)
        {
            return null;
        }

        return enemy.Phase.Scatter ?? PassPilot.ScatterBearing(enemy, missile, Clearance, around);
    }
}
