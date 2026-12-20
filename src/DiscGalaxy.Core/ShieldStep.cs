namespace DiscGalaxy.Core;

/// <summary>The shield after one step (<see cref="Core.Shield.Step"/>) and the energy bar after paying for it.</summary>
public readonly record struct ShieldStep(Shield Shield, EnergyBar Energy);
