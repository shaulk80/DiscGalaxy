namespace DiscGalaxy.Core;

/// <summary>Mines after one step (<see cref="MineField.Step"/>).</summary>
/// <param name="Mines">Those still out.</param>
/// <param name="Targets">The targets after the blasts' damage.</param>
/// <param name="Hits">One for every target a blast reached in this step.</param>
/// <param name="Blasts">The mines that blew up in this step.</param>
public sealed record MinesResolved(IReadOnlyList<Mine> Mines, IReadOnlyList<ITarget> Targets, IReadOnlyList<ShotHit> Hits, IReadOnlyList<Blast> Blasts);
