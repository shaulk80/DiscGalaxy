namespace DiscGalaxy.Core;

/// <summary>
/// The raid cycle of an enemy (<see cref="RaidBehavior"/>): when each phase moves on. A hold ends once its time is up
/// and the ship is within the rush range; a signal ends after its time, in a rush. A rush ends in a retreat only when
/// it strikes the ship (<see cref="Enemy.Strike"/>). It ends in a regroup, a short hold, when the ship falls behind
/// its nose (it missed), when it has lost ground on the ship for a while, or when its time is up; a regroup ends like
/// a hold, after its own time. A retreat ends in a hold once it is back near the hold distance, or when its time is up.
/// </summary>
public static class RaidCycle
{
    public static RaidState Next(Enemy enemy, RaidBehavior behavior, ShipState ship, double deltaSeconds)
    {
        var raid = enemy.Raid with { Seconds = enemy.Raid.Seconds + deltaSeconds };
        if (raid.Phase == RaidPhase.Rush)
        {
            return Rushed(enemy, behavior, ship, raid, deltaSeconds);
        }

        var distance = (ship.Position - enemy.Position).Length;
        var next = raid.Phase switch
        {
            RaidPhase.Hold => Held(raid, behavior.HoldSeconds, behavior, distance),
            RaidPhase.Regroup => Held(raid, behavior.RegroupSeconds, behavior, distance),
            RaidPhase.Signal => raid.Seconds >= behavior.SignalSeconds ? RaidPhase.Rush : RaidPhase.Signal,
            _ => raid.Seconds >= behavior.RunSeconds || distance >= behavior.HoldDistance - RaidPilot.HoldRadius(behavior.HoldDistance) ? RaidPhase.Hold : RaidPhase.Retreat,
        };

        return next == raid.Phase ? raid : RaidState.Begin(next);
    }

    /// <summary>A hold or a regroup ends in a signal once it has lasted the seconds and the ship is within the rush range.</summary>
    private static RaidPhase Held(RaidState raid, double seconds, RaidBehavior behavior, double distance)
    {
        return raid.Seconds >= seconds && distance <= behavior.RushRange ? RaidPhase.Signal : raid.Phase;
    }

    /// <summary>A rush goes on while the ship is ahead and it gains on it, up to the rush's time; then it regroups.</summary>
    private static RaidState Rushed(Enemy enemy, RaidBehavior behavior, ShipState ship, RaidState raid, double deltaSeconds)
    {
        var losing = RaidPilot.ClosingSpeed(enemy, ship) <= 0 ? raid.LosingSeconds + deltaSeconds : 0;
        var over = Passed(enemy, ship.Position - enemy.Position)
            || losing >= behavior.LoseSeconds
            || raid.Seconds >= behavior.RushSeconds;
        return over ? RaidState.Begin(RaidPhase.Regroup) : raid with { LosingSeconds = losing };
    }

    /// <summary>True when the ship lies behind the enemy's nose, more than a right angle off it.</summary>
    private static bool Passed(Enemy enemy, Vec2 toShip)
    {
        return toShip.Dot(Vec2.FromAngle(enemy.Motion.Heading)) < 0;
    }
}
