namespace DiscGalaxy.Core;

/// <summary>The targets' mines after one step (<see cref="HostileMineField.Step"/>).</summary>
/// <param name="Ship">The ship after the blasts that reached it.</param>
/// <param name="Mines">Those still out.</param>
/// <param name="ShipHits">The blasts that reached the ship.</param>
/// <param name="Blasts">The mines that blew up in this step, whether they reached the ship or not.</param>
public sealed record HostileMinesResolved(Ship Ship, IReadOnlyList<HostileMine> Mines, IReadOnlyList<ShipHit> ShipHits, IReadOnlyList<Blast> Blasts);
