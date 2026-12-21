namespace DiscGalaxy.Core;

/// <summary>A firing cycle (<see cref="IFiringCycle"/>) after one step and the shot that is due in it, if any.</summary>
/// <param name="Shot">The place of the shot in its burst, from 0; null when none is due.</param>
/// <param name="OpensBurst">True when the shot is the one that ends the wind-up.</param>
public readonly record struct CycleStep(GunState Gun, int? Shot = null, bool OpensBurst = false);
