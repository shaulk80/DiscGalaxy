namespace DiscGalaxy.Core;

/// <summary>Missiles after one step of flight (<see cref="MissileFlight.Step"/>).</summary>
/// <param name="Missiles">Those still flying.</param>
/// <param name="Targets">The targets after the blasts' damage.</param>
/// <param name="Hits">One for every target a blast damaged in this step.</param>
/// <param name="Blasts">The missiles that exploded in this step.</param>
public sealed record MissilesResolved(IReadOnlyList<Missile> Missiles, IReadOnlyList<ITarget> Targets, IReadOnlyList<ShotHit> Hits, IReadOnlyList<Blast> Blasts);
