namespace DiscGalaxy.Core;

/// <summary>
/// The pass cycle of an enemy (<see cref="PassBehavior"/>): where each phase flies (<see cref="Goal"/>) and when it
/// moves on (<see cref="Next"/>). A run-in ends after its burst, or nearer than the break distance, or when its time
/// is up, but never during a wind-up or a burst. The break-away flies past the ship and ends on the far side. The
/// regroup waits behind the ship until the whole swarm (the unbroken enemies of its kind) is there and gathered, or
/// until the last one to arrive has waited <see cref="PassBehavior.PhaseSeconds"/>; then they all leave in the
/// same step, each to its own bearing, spread evenly around the ship in the order they sit around it, so their
/// paths do not cross. The swing-out ends at the bearing. Goals are kept inside the wall.
/// </summary>
public static class PassCycle
{
    /// <summary>The pass state after one step; every swarm member reads the same targets, so a regroup ends for all at once.</summary>
    public static PassState Next(Enemy enemy, PassBehavior behavior, Surroundings around, double deltaSeconds)
    {
        var pass = enemy.Pass with { Seconds = enemy.Pass.Seconds + deltaSeconds };
        var timeUp = pass.Seconds >= behavior.PhaseSeconds;
        var ship = around.Ship.Position;
        return pass.Phase switch
        {
            PassPhase.RunIn => RunInDone(enemy, behavior, pass, ship, timeUp) ? PassState.Begin(PassPhase.BreakAway, (enemy.Position - ship).Angle) : pass,
            PassPhase.BreakAway => BreakDone(enemy, behavior, pass, ship) || timeUp ? PassState.Begin(PassPhase.Regroup, 0) : pass,
            PassPhase.Regroup => SwarmLeaves(enemy, behavior, around) ? PassState.Begin(PassPhase.SwingOut, Bearing(enemy, around)) : pass,
            _ => timeUp || (Goal(enemy with { Pass = pass }, behavior, around) - enemy.Position).Length <= behavior.ArriveRadius ? PassState.Begin(PassPhase.RunIn, pass.Bearing) : pass,
        };
    }

    /// <summary>
    /// Where the enemy's phase flies: in a run-in the lead point (<see cref="EnemyPilot.LeadPoint"/>); in a
    /// break-away twice the break distance past the ship; in a regroup the gathering point behind the ship; in a
    /// swing-out its bearing point.
    /// </summary>
    public static Vec2 Goal(Enemy enemy, PassBehavior behavior, Surroundings around)
    {
        var ship = around.Ship.Position;
        return enemy.Pass.Phase switch
        {
            PassPhase.RunIn => EnemyPilot.LeadPoint(enemy, around.Ship),
            PassPhase.BreakAway => Inside(enemy, behavior, ship - (Vec2.FromAngle(enemy.Pass.Bearing) * (2 * behavior.BreakDistance)), around.Arena),
            PassPhase.Regroup => GatheringPoint(enemy, behavior, around),
            _ => Inside(enemy, behavior, ship + (Vec2.FromAngle(enemy.Pass.Bearing) * behavior.PassDistance), around.Arena),
        };
    }

    /// <summary>The regroup's point: the regroup distance behind the ship, against its nose, kept inside the wall.</summary>
    public static Vec2 GatheringPoint(Enemy enemy, PassBehavior behavior, Surroundings around)
    {
        var ship = around.Ship;
        var behind = Vec2.FromAngle(ship.Heading + Math.PI) * behavior.RegroupDistance;
        return Inside(enemy, behavior, ship.Position + behind, around.Arena);
    }

    /// <summary>The unbroken enemies of its kind, itself among them, as they were at the start of the step.</summary>
    public static IEnumerable<Enemy> Swarm(Enemy enemy, Surroundings around)
    {
        return around.Targets.OfType<Enemy>().Where(mate => IsMate(enemy, mate));
    }

    private static bool IsMate(Enemy enemy, Enemy other)
    {
        return !other.IsBroken && other.Kind.Id == enemy.Kind.Id;
    }

    private static bool RunInDone(Enemy enemy, PassBehavior behavior, PassState pass, Vec2 ship, bool timeUp)
    {
        var gunIdle = !enemy.Gun.Firing && enemy.Gun.WindUp == 0;
        var near = (enemy.Position - ship).Length < behavior.BreakDistance;
        return gunIdle && (pass.Fired || near || timeUp);
    }

    /// <summary>Past the ship, on the side away from where it came from, and the break distance from it.</summary>
    private static bool BreakDone(Enemy enemy, PassBehavior behavior, PassState pass, Vec2 ship)
    {
        var offset = enemy.Position - ship;
        return offset.Dot(Vec2.FromAngle(pass.Bearing)) < 0 && offset.Length > behavior.BreakDistance;
    }

    private static bool SwarmLeaves(Enemy enemy, PassBehavior behavior, Surroundings around)
    {
        var swarm = Swarm(enemy, around).ToList();
        if (swarm.Any(mate => mate.Pass.Phase != PassPhase.Regroup))
        {
            return false;
        }

        var point = GatheringPoint(enemy, behavior, around);
        var gathered = swarm.All(mate => (mate.Position - point).Length <= behavior.ArriveRadius);
        var lastWaited = swarm.Min(mate => mate.Pass.Seconds);
        return gathered || lastWaited >= behavior.PhaseSeconds;
    }

    /// <summary>
    /// Its bearing for the next run-in: the swarm's members are ranked by their angle around the ship, seen from
    /// behind it (ties by their order in the fight), and the bearings are spread evenly around the ship, the middle
    /// rank straight behind it.
    /// </summary>
    private static double Bearing(Enemy enemy, Surroundings around)
    {
        var ship = around.Ship.Position;
        var behind = around.Ship.Heading + Math.PI;
        var own = AngleFromBehind(enemy.Position - ship, behind);
        var count = 0;
        var rank = 0;
        for (var index = 0; index < around.Targets.Count; index++)
        {
            if (around.Targets[index] is not Enemy mate || !IsMate(enemy, mate))
            {
                continue;
            }

            count++;
            var angle = AngleFromBehind(mate.Position - ship, behind);
            if (angle < own || (angle == own && index < around.Self))
            {
                rank++;
            }
        }

        return behind + ((rank - ((count - 1) / 2.0)) * Math.Tau / Math.Max(count, 1));
    }

    private static double AngleFromBehind(Vec2 offset, double behind)
    {
        return Math.IEEERemainder(offset.Angle - behind, Math.Tau);
    }

    /// <summary>
    /// The point, moved where the enemy's hull and clearance are inside the wall and clear of the asteroids: pulled in
    /// from the wall, then pushed straight out of each asteroid it is too near.
    /// </summary>
    private static Vec2 Inside(Enemy enemy, PassBehavior behavior, Vec2 point, ArenaLayout arena)
    {
        var margin = behavior.Clearance + enemy.Kind.HullShape.Reach;
        var limit = Math.Max(0, arena.Radius - margin);
        var free = point.Length <= limit ? point : point * (limit / point.Length);
        foreach (var asteroid in arena.Asteroids)
        {
            var offset = free - asteroid.Shape.Center;
            var room = asteroid.Radius + margin;
            if (offset.Length < room)
            {
                // The data keeps asteroids off the arena center, so a point on one goes toward the center.
                var away = offset.Length > 0 ? offset * (1 / offset.Length) : asteroid.Shape.Center * (-1 / asteroid.Shape.Center.Length);
                free = asteroid.Shape.Center + (away * room);
            }
        }

        return free;
    }
}
