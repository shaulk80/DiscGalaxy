using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Firing one aimed burst from where it is: the "snipe" part of a phase in game/data/enemies (the Skarn marksman, decision
/// 0060). The enemy brakes and keeps its nose, and the line along it, ahead of the ship: on the point the ship reaches as the
/// shot does, if it flies straight on once the enemy stops turning. It stops <paramref name="Steady"/> seconds before the
/// shot, so the pilot can leave the line. It starts no wind-up with an asteroid between it and the ship, but one that has
/// begun goes on, so the pilot can take cover. The phase is a success after the burst and a miss when none came in time.
/// </summary>
/// <param name="FireCone">Radians the point it aims at may be off the nose for a wind-up to start (half the cone).</param>
/// <param name="Steady">Seconds before the burst from which on it no longer turns.</param>
/// <param name="MaxSeconds">The longest it waits for a wind-up to start.</param>
public sealed record SnipePart(
    [property: JsonPropertyName("fireCone"), JsonRequired] double FireCone,
    [property: JsonPropertyName("steady"), JsonRequired] double Steady,
    [property: JsonPropertyName("maxSeconds"), JsonRequired] double MaxSeconds) : IPhasePart
{
    /// <summary>Notes too whether an asteroid lies between it and the ship, so it holds its fire.</summary>
    public PhaseState Counted(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return enemy.Phase with { Seconds = enemy.Phase.Seconds + deltaSeconds, HoldsBack = around.Arena.Blocks(enemy.Position, around.Ship.Position) };
    }

    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        if (enemy.Gun.Signaling)
        {
            return PhaseOutcome.Going;
        }

        if (enemy.Phase.Fired)
        {
            return PhaseOutcome.Success;
        }

        return enemy.Phase.Seconds >= MaxSeconds ? PhaseOutcome.Miss : PhaseOutcome.Going;
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        var facing = EnemyPilot.IsSteady(enemy, Steady) ? Vec2.FromAngle(enemy.Motion.Heading) : Aim(enemy, around.Ship);
        return EnemyPilot.Turned(enemy, facing, deltaSeconds) with { Brake = 1 };
    }

    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return !enemy.Phase.Fired
            && !enemy.Phase.HoldsBack
            && enemy.Kind.Gun is { } gun
            && (ship.Position - enemy.Position).Length <= gun.Range
            && Math.Abs(EnemyPilot.Gap(enemy, Aim(enemy, ship))) <= FireCone;
    }

    public string? Error(string name)
    {
        return DataChecks.Positive($"{name}.fireCone", FireCone)
            ?? DataChecks.NonNegative($"{name}.steady", Steady)
            ?? DataChecks.Positive($"{name}.maxSeconds", MaxSeconds);
    }

    /// <summary>From the enemy to where a round meets the ship if it stops turning now and fires <see cref="Steady"/> seconds later.</summary>
    private Vec2 Aim(Enemy enemy, ShipState ship)
    {
        return EnemyPilot.LeadPoint(enemy, ship) + (ship.Velocity * (enemy.Kind.AimLead * Steady)) - enemy.Position;
    }
}
