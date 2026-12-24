namespace DiscGalaxy.Core;

/// <summary>The beams between enemies after one step (<see cref="CrossbeamFire.Step"/>).</summary>
/// <param name="Ship">The ship after the burns.</param>
/// <param name="Beams">Those that warn or burn, for drawing.</param>
/// <param name="ShipHits">The burns on the ship, one for each beam that touched it.</param>
/// <param name="BurnSeconds">How long the ship has burned without a break; 0 when no beam touched it.</param>
public sealed record CrossbeamsResolved(Ship Ship, IReadOnlyList<Crossbeam> Beams, IReadOnlyList<ShipHit> ShipHits, double BurnSeconds)
{
    /// <summary>The loops of the beams that burn (<see cref="CrossbeamPart.Sound"/>), whether they touch the ship or not.</summary>
    public IEnumerable<string> Loops => Beams.Where(beam => beam.IsBurning).Select(beam => beam.Part.Sound);
}
