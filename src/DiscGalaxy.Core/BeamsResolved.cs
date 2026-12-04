namespace DiscGalaxy.Core;

/// <summary>Beams after they met what was in their way (<see cref="BeamStrike.Resolve"/>).</summary>
/// <param name="Beams">Each beam from the ship to where it stopped, for drawing.</param>
/// <param name="Drones">The drones after the beams' damage.</param>
/// <param name="Hits">What the beams touched in this step.</param>
public sealed record BeamsResolved(IReadOnlyList<Segment> Beams, IReadOnlyList<Drone> Drones, IReadOnlyList<ShotHit> Hits);
