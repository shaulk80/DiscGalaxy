using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Holding off at a middle distance: the "standoff" part of a phase in game/data/enemies (the Brakk gunship). The
/// enemy closes in while the ship is farther than <see cref="KeepDistance"/> and brakes nearer, steering around
/// asteroids (<see cref="StandoffPilot"/>). Its gun winds up whenever the ship is within range and the lead point
/// within the fire cone. With a <see cref="MissileReaction"/> it guards against a missile locked on it: until the
/// missile is gone it turns its front, and the shield there, to the missile and starts no wind-up; a wind-up or a burst
/// that has begun goes on first. With a <see cref="ShieldWait"/> it starts no wind-up for a while as long as the ship's
/// shield is up, its nose on the lead point, ready to fire. With a <see cref="Spacing"/> it slides sideways off others of
/// its kind, so two that hold do not sit on each other (decision 0054). Its turn rate (its flight values) decides how fast a ship circling it reaches its flanks. The
/// part never ends by itself.
/// </summary>
/// <param name="FireCone">Radians the lead point may be off the nose for a wind-up to start (half the cone).</param>
/// <param name="KeepDistance">Pixels from the ship it closes in to, and stops at.</param>
/// <param name="Clearance">Pixels it keeps from asteroids.</param>
/// <param name="MissileReaction">Seconds after the launch of a missile locked on it that it turns to the missile; left out, it does not react.</param>
/// <param name="ShieldWait">How long a wind-up waits for the ship's shield to drop; left out, it does not look at the shield.</param>
/// <param name="Spacing">Pixels between its center and that of another of its kind below which it slides aside; left out, it does not.</param>
public sealed record StandoffPart(
    [property: JsonPropertyName("fireCone"), JsonRequired] double FireCone,
    [property: JsonPropertyName("keepDistance"), JsonRequired] double KeepDistance,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance,
    [property: JsonPropertyName("missileReaction")] double? MissileReaction = null,
    [property: JsonPropertyName("shieldWait")] ShieldWaitParameters? ShieldWait = null,
    [property: JsonPropertyName("spacing")] double Spacing = 0) : IPhasePart
{
    /// <summary>
    /// Notes too whether it guards against a missile (one is noticed and its gun gives no signal), and how long its next
    /// wind-up has waited for the ship's shield; that count starts over with each attack.
    /// </summary>
    public PhaseState Counted(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        var guarding = !enemy.Gun.Signaling && MissileWatch.AtSelf(enemy, around, MissileReaction) is not null;
        var phase = enemy.Phase with { Seconds = enemy.Phase.Seconds + deltaSeconds, Guarding = guarding };
        if (enemy.Gun.Signaling)
        {
            return phase with { HoldsBack = false, HeldBackSeconds = 0 };
        }

        var due = !guarding && enemy.Gun.Cooldown <= 0 && EnemyPilot.Aims(enemy, around.Ship, FireCone);
        return ShieldWait?.Counted(phase, due, around, deltaSeconds) ?? phase;
    }

    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        return PhaseOutcome.Going;
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        var missile = enemy.Phase.Guarding ? MissileWatch.AtSelf(enemy, around, MissileReaction) : null;
        return StandoffPilot.Steer(enemy, KeepDistance, Clearance, Spacing, missile?.Position, around, deltaSeconds);
    }

    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return !enemy.Phase.Guarding && !enemy.Phase.HoldsBack && EnemyPilot.Aims(enemy, ship, FireCone);
    }

    public string? Error(string name)
    {
        return DataChecks.Positive($"{name}.fireCone", FireCone)
            ?? DataChecks.Positive($"{name}.keepDistance", KeepDistance)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance)
            ?? DataChecks.NonNegative($"{name}.missileReaction", MissileReaction ?? 0)
            ?? DataChecks.NonNegative($"{name}.spacing", Spacing)
            ?? ShieldWait?.Error($"{name}.shieldWait");
    }
}
