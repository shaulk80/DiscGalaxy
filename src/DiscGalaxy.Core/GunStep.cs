namespace DiscGalaxy.Core;

/// <summary>A turret's gun after one step (<see cref="GunState.Step"/>) and the round it fired in it, if any.</summary>
/// <param name="OpensBurst">True when the round is the first of its burst, the one that ends the wind-up.</param>
public readonly record struct GunStep(GunState Gun, Round? Round, bool OpensBurst = false);
