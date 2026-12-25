namespace DiscGalaxy.Core;

/// <summary>
/// Flies an enemy that strikes out of a cloak (<see cref="AmbushPart"/>). Cloaked, it closes in and circles near the ship, so
/// the pilot cannot tell on which side it will come out, then turns its nose onto the ship. When its cloak is gone first, it flies
/// straight at the ship until it is in range. From the start of its wind-up it keeps pace with the ship; before the burst it
/// stops turning, so the burst flies where the line warned. Between attacks it circles the ship at its distance, which takes
/// it away from a ship that comes near.
/// </summary>
public static class AmbushPilot
{
    /// <summary>It flies to a point at this share of its strike distance, so it comes well within it.</summary>
    private const double StrikeShare = 0.7;

    /// <summary>Attacking uncloaked, it stops closing in at this share of its gun's range.</summary>
    private const double RangeShare = 0.7;

    internal static ShipInput Steer(Enemy enemy, AmbushPart part, Surroundings around, double deltaSeconds)
    {
        if (enemy.Gun.Signaling)
        {
            var steady = IsSteady(enemy, part);
            return Facing(enemy, steady ? Vec2.FromAngle(enemy.Motion.Heading) : Aim(enemy, around.Ship), around, deltaSeconds);
        }

        if (enemy.IsCloaked)
        {
            return Stalk(enemy, part, around, deltaSeconds);
        }

        return AmbushPart.IsDue(enemy)
            ? CloseIn(enemy, part, around, deltaSeconds)
            : Circling.Steer(enemy, part.Distance, part.Lead, part.Clearance, around, deltaSeconds);
    }

    /// <summary>Close round the ship until it may strike; then, nose on the ship, waiting for the aim.</summary>
    private static ShipInput Stalk(Enemy enemy, AmbushPart part, Surroundings around, double deltaSeconds)
    {
        return part.IsInPlace(enemy, around.Ship) && !enemy.Phase.HoldsBack
            ? Facing(enemy, Aim(enemy, around.Ship), around, deltaSeconds)
            : Circling.Steer(enemy, part.StrikeDistance * StrikeShare, part.Lead, part.Clearance, around, deltaSeconds);
    }

    /// <summary>Straight at the ship, round asteroids, until it is well in range with a clear line; there, nose on the ship.</summary>
    private static ShipInput CloseIn(Enemy enemy, AmbushPart part, Surroundings around, double deltaSeconds)
    {
        var inRange = enemy.Kind.Gun is { } gun && (around.Ship.Position - enemy.Position).Length <= gun.Range * RangeShare;
        return inRange && !enemy.Phase.HoldsBack
            ? Facing(enemy, Aim(enemy, around.Ship), around, deltaSeconds)
            : PassPilot.FlyTo(enemy, around.Ship.Position, EnemyPilot.Obstacles(enemy, around), part.Clearance, 0, around, deltaSeconds);
    }

    private static ShipInput Facing(Enemy enemy, Vec2 facing, Surroundings around, double deltaSeconds)
    {
        return RaidPilot.Paced(EnemyPilot.Turned(enemy, facing, deltaSeconds), enemy, around.Ship);
    }

    /// <summary>From the enemy to the point where a round fired now would meet the ship.</summary>
    private static Vec2 Aim(Enemy enemy, ShipState ship)
    {
        return EnemyPilot.LeadPoint(enemy, ship) - enemy.Position;
    }

    /// <summary>True in the last part of the wind-up and through the burst, when it no longer turns.</summary>
    private static bool IsSteady(Enemy enemy, AmbushPart part)
    {
        return enemy.Gun.Firing || enemy.Gun.WindUp >= (enemy.Kind.Gun?.WindUp ?? 0) - part.Steady;
    }
}
