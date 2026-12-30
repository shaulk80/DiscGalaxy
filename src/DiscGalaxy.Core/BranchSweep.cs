namespace DiscGalaxy.Core;

/// <summary>Where a thrown branch is after a step, and how it moved in it: the loose debris it knocks aside (<see cref="LooseDebris.Swept"/>).</summary>
/// <param name="Shape">The circle it sweeps.</param>
/// <param name="Velocity">Pixels per second; none while it hangs at the end of its reach.</param>
public readonly record struct BranchSweep(Circle Shape, Vec2 Velocity);
