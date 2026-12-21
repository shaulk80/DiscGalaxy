namespace DiscGalaxy.Core;

/// <summary>The hostile mortars' shells after one step (<see cref="MortarFire.Step"/>).</summary>
/// <param name="Ship">The ship after the bursts that reached it.</param>
/// <param name="Shells">Those still in flight.</param>
/// <param name="ShipHits">The bursts that reached the ship.</param>
/// <param name="Blasts">The shells that burst in this step, whether they reached the ship or not.</param>
public sealed record MortarFireResolved(Ship Ship, IReadOnlyList<MortarShell> Shells, IReadOnlyList<ShipHit> ShipHits, IReadOnlyList<Blast> Blasts);
