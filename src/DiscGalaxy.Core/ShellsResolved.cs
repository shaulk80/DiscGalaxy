namespace DiscGalaxy.Core;

/// <summary>Shells after one step (<see cref="ShellFlight.Step"/>).</summary>
/// <param name="Shells">Those still in flight.</param>
/// <param name="Targets">The targets after the blasts' damage.</param>
/// <param name="Hits">One for every target a blast reached in this step.</param>
/// <param name="Blasts">The shells that exploded in this step.</param>
public sealed record ShellsResolved(IReadOnlyList<Shell> Shells, IReadOnlyList<ITarget> Targets, IReadOnlyList<ShotHit> Hits, IReadOnlyList<Blast> Blasts);
