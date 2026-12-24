using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Holding off at mid-range and throwing a branch that comes back: the "throw" part of a phase in game/data/enemies (the
/// Choir verger, decision 0058). The enemy slides round the ship with its nose on it (<see cref="ThrowPilot"/>). Its
/// thrower (<see cref="EnemyKind.Thrower"/>) winds up when the ship is within range, the point where the branch would meet
/// it lies within the fire cone, the branch, as wide as it is, would meet no asteroid before the ship, and the last branch is back. It winds up at any
/// distance within range, however near. The part never ends by itself.
/// </summary>
/// <param name="Distance">Pixels from the ship it holds.</param>
/// <param name="NearDistance">Pixels from the ship below which it turns away and makes for its distance until its next throw is near; below <paramref name="Distance"/>.</param>
/// <param name="Lead">Radians round the ship that the point it slides to lies ahead of it.</param>
/// <param name="SlideSpeed">Pixels per second it slides round the ship.</param>
/// <param name="FireCone">Radians the point it aims at may be off the nose for a wind-up to start (half the cone).</param>
/// <param name="Clearance">Pixels it keeps from asteroids and the ship; its goal keeps it from other enemies too.</param>
public sealed record ThrowPart(
    [property: JsonPropertyName("distance"), JsonRequired] double Distance,
    [property: JsonPropertyName("nearDistance"), JsonRequired] double NearDistance,
    [property: JsonPropertyName("lead"), JsonRequired] double Lead,
    [property: JsonPropertyName("slideSpeed"), JsonRequired] double SlideSpeed,
    [property: JsonPropertyName("fireCone"), JsonRequired] double FireCone,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance) : IPhasePart
{
    /// <summary>Notes too whether it cannot throw: its branch is out, or an asteroid is in the way to the ship or to the point it aims at.</summary>
    public PhaseState Counted(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        var holdsBack = HostileBranchFlight.IsOut(around.HostileBranches, around.Self)
            || ThrowPilot.IsThrowBlocked(enemy, around);
        return enemy.Phase with { Seconds = enemy.Phase.Seconds + deltaSeconds, HoldsBack = holdsBack };
    }

    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        return PhaseOutcome.Going;
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return ThrowPilot.Steer(enemy, this, around, deltaSeconds);
    }

    public bool MayFire(Enemy enemy, ShipState ship)
    {
        var inRange = enemy.Kind.Thrower?.Reaches((ship.Position - enemy.Position).Length) == true;
        return inRange && !enemy.Phase.HoldsBack && Math.Abs(EnemyPilot.Gap(enemy, ThrowPilot.Aim(enemy, ship))) <= FireCone;
    }

    public string? Error(string name)
    {
        return DataChecks.Positive($"{name}.distance", Distance)
            ?? DataChecks.NonNegative($"{name}.nearDistance", NearDistance)
            ?? (NearDistance < Distance ? null : $"'{name}.nearDistance' must be below 'distance'.")
            ?? Circling.LeadError($"{name}.lead", Lead)
            ?? DataChecks.NonNegative($"{name}.slideSpeed", SlideSpeed)
            ?? DataChecks.Positive($"{name}.fireCone", FireCone)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance);
    }
}
