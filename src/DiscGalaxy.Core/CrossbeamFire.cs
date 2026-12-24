namespace DiscGalaxy.Core;

/// <summary>
/// The beams between enemies for one step (decision 0057): one that burns takes its share of the step's damage from a
/// ship that touches it (<see cref="ShipReach.Beam"/>). The raised shield takes it as it takes a round, and Reflect does nothing to
/// it, since no round meets the ring. An asteroid in the beam puts it out as long as it lies there; other targets do not.
/// </summary>
public static class CrossbeamFire
{
    /// <summary>A burn that goes on shows and sounds as a new hit this often, in seconds; the steps between are quiet (<see cref="ShipHit.Quiet"/>).</summary>
    private const double BiteSeconds = 0.4;

    /// <param name="ship">The ship at the end of the step.</param>
    /// <param name="burnSeconds">How long the ship has burned without a break before this step (<see cref="Fight.BurnSeconds"/>).</param>
    public static CrossbeamsResolved Step(Ship ship, IReadOnlyList<ITarget> targets, double burnSeconds, ShipParameters parameters, ArenaLayout arena, double deltaSeconds)
    {
        var beams = Crossbeams.Of(targets, arena);
        if (beams.Count == 0)
        {
            return new CrossbeamsResolved(ship, beams, [], 0);
        }

        var struck = ship;
        var hull = parameters.HullShape.Placed(ship.Motion.Position, ship.Motion.Heading);
        var quiet = Math.Floor(burnSeconds / BiteSeconds) == Math.Floor((burnSeconds - deltaSeconds) / BiteSeconds);
        var hits = new List<ShipHit>();
        foreach (var beam in beams.Where(beam => beam.IsBurning))
        {
            if (ShipReach.Beam(struck, beam.Line, beam.Part.Width / 2, hull, parameters.Shield) is { } point)
            {
                var hit = struck.Struck(beam.Part.DamagePerSecond * deltaSeconds, point, parameters.Shield, targets[beam.First].Source(ShipAttack.Crossbeam));
                struck = hit.Ship;
                hits.Add(hit.Hit with { Quiet = quiet });
            }
        }

        return new CrossbeamsResolved(struck, beams, hits, hits.Count > 0 ? burnSeconds + deltaSeconds : 0);
    }
}
