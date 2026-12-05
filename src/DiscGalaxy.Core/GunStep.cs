namespace DiscGalaxy.Core;

/// <summary>A turret's gun after one step (<see cref="GunState.Step"/>) and the round it fired in it, if any.</summary>
public readonly record struct GunStep(GunState Gun, Round? Round);
