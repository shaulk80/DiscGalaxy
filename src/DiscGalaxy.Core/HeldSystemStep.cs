namespace DiscGalaxy.Core;

/// <summary>A held system after one step (<see cref="HeldSystem.Step"/>) and the energy bar after paying for it.</summary>
public readonly record struct HeldSystemStep(HeldSystem System, EnergyBar Energy);
