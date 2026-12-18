namespace DiscGalaxy.Core;

/// <summary>
/// The pass cycle of an enemy (<see cref="PassBehavior"/>): where each phase flies (<see cref="Goal"/>) and when it
/// moves on (<see cref="Next"/>). A run-in ends after its burst, or nearer than the break distance, or when its time
/// is up, but never during a wind-up or a burst. The break-away flies past the ship and ends on the far side. The
/// regroup waits behind the ship until the whole swarm (the unbroken enemies of its kind) is there and gathered, or
/// until the last one to arrive has waited <see cref="PassBehavior.PhaseSeconds"/>; then they all leave in the
/// same step, each to its own bearing, spread evenly around the ship in the order they sit around it, so their
/// paths do not cross. The swing-out ends at the bearing. Goals are kept inside the wall and off the asteroids and other kinds of enemy (<see cref="EnemyPilot.Clear"/>).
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
            PassPhase.Regroup => SwarmLeaves(enemy, behavior, around) ? PassState.Begin(PassPhase.SwingOut, Swarm.Bearing(enemy, around)) : pass,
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
            PassPhase.BreakAway => EnemyPilot.Clear(enemy, behavior.Clearance, ship - (Vec2.FromAngle(enemy.Pass.Bearing) * (2 * behavior.BreakDistance)), around),
            PassPhase.Regroup => GatheringPoint(enemy, behavior, around),
            _ => EnemyPilot.Clear(enemy, behavior.Clearance, ship + (Vec2.FromAngle(enemy.Pass.Bearing) * behavior.PassDistance), around),
        };
    }

    /// <summary>The regroup's point: the regroup distance behind the ship, against its nose, kept inside the wall.</summary>
    public static Vec2 GatheringPoint(Enemy enemy, PassBehavior behavior, Surroundings around)
    {
        var ship = around.Ship;
        var behind = Vec2.FromAngle(ship.Heading + Math.PI) * behavior.RegroupDistance;
        return EnemyPilot.Clear(enemy, behavior.Clearance, ship.Position + behind, around);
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
        var swarm = Swarm.Members(enemy, around).ToList();
        if (swarm.Any(mate => mate.Pass.Phase != PassPhase.Regroup))
        {
            return false;
        }

        var point = GatheringPoint(enemy, behavior, around);
        var gathered = swarm.All(mate => (mate.Position - point).Length <= behavior.ArriveRadius);
        var lastWaited = swarm.Min(mate => mate.Pass.Seconds);
        return gathered || lastWaited >= behavior.PhaseSeconds;
    }
}
