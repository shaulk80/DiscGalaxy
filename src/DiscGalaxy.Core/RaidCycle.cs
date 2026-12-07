namespace DiscGalaxy.Core;

/// <summary>
/// The raid cycle of an enemy (<see cref="RaidBehavior"/>): when each phase moves on. A hold ends once its time is up
/// and the ship is within the rush range; a signal ends after its time, in a rush. A rush ends in a retreat when it
/// strikes the ship (<see cref="Enemy.Strike"/>), when the ship falls behind its nose (it missed), or when its time is
/// up. A retreat ends in a hold once it is back near the hold distance, or when its time is up.
/// </summary>
public static class RaidCycle
{
    public static RaidState Next(Enemy enemy, RaidBehavior behavior, ShipState ship, double deltaSeconds)
    {
        var raid = enemy.Raid with { Seconds = enemy.Raid.Seconds + deltaSeconds };
        var toShip = ship.Position - enemy.Position;
        var distance = toShip.Length;
        var next = raid.Phase switch
        {
            RaidPhase.Hold => raid.Seconds >= behavior.HoldSeconds && distance <= behavior.RushRange ? RaidPhase.Signal : RaidPhase.Hold,
            RaidPhase.Signal => raid.Seconds >= behavior.SignalSeconds ? RaidPhase.Rush : RaidPhase.Signal,
            RaidPhase.Rush => raid.Seconds >= behavior.RunSeconds || Passed(enemy, toShip) ? RaidPhase.Retreat : RaidPhase.Rush,
            _ => raid.Seconds >= behavior.RunSeconds || distance >= behavior.HoldDistance - RaidPilot.HoldRadius(behavior) ? RaidPhase.Hold : RaidPhase.Retreat,
        };

        return next == raid.Phase ? raid : RaidState.Begin(next);
    }

    /// <summary>True when the ship lies behind the enemy's nose, more than a right angle off it.</summary>
    private static bool Passed(Enemy enemy, Vec2 toShip)
    {
        return toShip.Dot(Vec2.FromAngle(enemy.Motion.Heading)) < 0;
    }
}
