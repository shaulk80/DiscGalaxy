namespace DiscGalaxy.Core;

/// <summary>
/// The targets' mines for one step (decision 0056): each ages; an armed one creeps toward the player's ship
/// (<see cref="HostileMine.Crept"/>) and blows up when the ship's hull, or the ring of its raised shield, reaches into its
/// trigger radius, and any mine blows up where it lies when its time runs out. The blast takes its damage from the ship
/// when it reaches it (<see cref="ShipReach"/>); the raised shield takes it as it takes a round, and Reflect does nothing
/// to it, since no round meets the ring. It does nothing to the targets nor to other mines.
/// </summary>
public static class HostileMineField
{
    /// <param name="ship">The ship at the end of the step.</param>
    public static HostileMinesResolved Step(Ship ship, IReadOnlyList<HostileMine> mines, ShipParameters parameters, ArenaLayout arena, double deltaSeconds)
    {
        var struck = ship;
        var hull = parameters.HullShape.Placed(ship.Motion.Position, ship.Motion.Heading);
        var lying = new List<HostileMine>();
        var hits = new List<ShipHit>();
        var blasts = new List<Blast>();
        foreach (var laid in mines)
        {
            var mine = (laid with { Age = laid.Age + deltaSeconds }).Crept(ship.Motion.Position, arena, deltaSeconds);
            var trigger = new Blast(mine.Position, mine.Layer.TriggerRadius);
            var triggered = mine.IsArmed && ShipReach.Blast(struck, trigger, hull, parameters.Shield) is not null;
            if (!triggered && !mine.IsSpent)
            {
                lying.Add(mine);
                continue;
            }

            var blast = trigger with { Radius = mine.Layer.BlastRadius };
            blasts.Add(blast);
            if (ShipReach.Blast(struck, blast, hull, parameters.Shield) is { } point)
            {
                var hit = struck.Struck(mine.Layer.Damage, point, parameters.Shield, mine.Attacker);
                struck = hit.Ship;
                hits.Add(hit.Hit);
            }
        }

        return new HostileMinesResolved(struck, lying, hits, blasts);
    }

    /// <summary>How many of the mines the target laid are out.</summary>
    /// <param name="layer">The target's index in <see cref="Fight.Targets"/>.</param>
    public static int Out(IReadOnlyList<HostileMine> mines, int layer)
    {
        return mines.Count(mine => mine.Shooter == layer);
    }
}
