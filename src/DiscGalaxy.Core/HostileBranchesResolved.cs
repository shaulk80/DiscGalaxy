namespace DiscGalaxy.Core;

/// <summary>The targets' thrown branches after one step (<see cref="HostileBranchFlight.Step"/>).</summary>
/// <param name="Ship">The ship after the hits.</param>
/// <param name="Branches">Those still out.</param>
/// <param name="ShipHits">The hits on the ship.</param>
/// <param name="Bounces">Where a branch met an asteroid or the wall and turned back.</param>
/// <param name="Reflections">Where Reflect met a branch.</param>
/// <param name="Sweeps">How those still out moved.</param>
public sealed record HostileBranchesResolved(Ship Ship, IReadOnlyList<HostileBranch> Branches, IReadOnlyList<ShipHit> ShipHits, IReadOnlyList<ShotHit> Bounces, IReadOnlyList<RoundReflected> Reflections, IReadOnlyList<BranchSweep> Sweeps);
