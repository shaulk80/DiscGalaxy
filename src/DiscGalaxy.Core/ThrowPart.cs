using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Holding off at mid-range and throwing a branch that comes back: the "throw" part of a phase in game/data/enemies (the
/// Choir verger, decision 0058). The enemy slides round the ship with its nose on it (<see cref="ThrowPilot"/>). Its
/// thrower (<see cref="EnemyKind.Thrower"/>) winds up when the ship is within range, the point where the branch would meet
/// it lies within the fire cone, the branch, as wide as it is, would meet no asteroid before the ship, and the last branch is back. It winds up at any
/// distance within range, however near. With a <see cref="MissileReaction"/> it meets a missile locked on it with the
/// branch in its hand: it turns its nose, and the guard there (<see cref="BranchScreen"/>), to the missile until that is
/// gone; a throw that is due or winding up comes first. The part never ends by itself.
/// </summary>
/// <param name="Distance">Pixels from the ship it holds.</param>
/// <param name="NearDistance">Pixels from the ship below which it turns away and makes for its distance until its next throw is near; below <paramref name="Distance"/>.</param>
/// <param name="Lead">Radians round the ship that the point it slides to lies ahead of it.</param>
/// <param name="SlideSpeed">Pixels per second it slides round the ship.</param>
/// <param name="FireCone">Radians the point it aims at may be off the nose for a wind-up to start (half the cone).</param>
/// <param name="Clearance">Pixels it keeps from asteroids and the ship; its goal keeps it from other enemies too.</param>
/// <param name="MissileReaction">Seconds after the launch of a missile locked on it that it turns to the missile (<see cref="MissileWatch"/>); left out, it does not react.</param>
/// <param name="Spacing">Pixels between its center and that of another of its kind below which it slides aside, so two do not fly as one; left out, it does not.</param>
public sealed record ThrowPart(
    [property: JsonPropertyName("distance"), JsonRequired] double Distance,
    [property: JsonPropertyName("nearDistance"), JsonRequired] double NearDistance,
    [property: JsonPropertyName("lead"), JsonRequired] double Lead,
    [property: JsonPropertyName("slideSpeed"), JsonRequired] double SlideSpeed,
    [property: JsonPropertyName("fireCone"), JsonRequired] double FireCone,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance,
    [property: JsonPropertyName("missileReaction")] double? MissileReaction = null,
    [property: JsonPropertyName("spacing")] double Spacing = 0) : IPhasePart
{
    /// <summary>
    /// Notes too whether it cannot throw (its branch is out, or an asteroid is in the way to the ship or to the point it aims
    /// at), and whether it guards against a missile: one is noticed, its branch is in its hand, and no throw is due or winding up.
    /// </summary>
    public PhaseState Counted(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        var isOut = HostileBranchFlight.IsOut(around.HostileBranches, around.Self);
        var holdsBack = isOut || ThrowPilot.IsThrowBlocked(enemy, around);
        // A throw that is due comes first, or one missile after another would keep it from ever throwing.
        var throwIsDue = enemy.Gun.Cooldown <= 0 && !holdsBack && IsInRange(enemy, around.Ship);
        var guarding = !isOut && !enemy.Gun.Signaling && !throwIsDue && MissileWatch.AtSelf(enemy, around, MissileReaction) is not null;
        return enemy.Phase with { Seconds = enemy.Phase.Seconds + deltaSeconds, HoldsBack = holdsBack, Guarding = guarding };
    }

    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        return PhaseOutcome.Going;
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        var missile = enemy.Phase.Guarding ? MissileWatch.AtSelf(enemy, around, MissileReaction) : null;
        return ThrowPilot.Steer(enemy, this, missile?.Position, around, deltaSeconds);
    }

    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return IsInRange(enemy, ship) && !enemy.Phase.HoldsBack && Math.Abs(EnemyPilot.Gap(enemy, ThrowPilot.Aim(enemy, ship))) <= FireCone;
    }

    private static bool IsInRange(Enemy enemy, ShipState ship)
    {
        return enemy.Kind.Thrower?.Reaches((ship.Position - enemy.Position).Length) == true;
    }

    public string? Error(string name)
    {
        return DataChecks.Positive($"{name}.distance", Distance)
            ?? DataChecks.NonNegative($"{name}.nearDistance", NearDistance)
            ?? (NearDistance < Distance ? null : $"'{name}.nearDistance' must be below 'distance'.")
            ?? Circling.LeadError($"{name}.lead", Lead)
            ?? DataChecks.NonNegative($"{name}.slideSpeed", SlideSpeed)
            ?? DataChecks.Positive($"{name}.fireCone", FireCone)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance)
            ?? DataChecks.NonNegative($"{name}.missileReaction", MissileReaction ?? 0)
            ?? DataChecks.NonNegative($"{name}.spacing", Spacing);
    }
}
