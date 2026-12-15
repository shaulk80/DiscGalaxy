namespace DiscGalaxy.Core;

/// <summary>The signature system after one step (<see cref="Signature.Step"/>) and the energy bar after paying for a start.</summary>
public readonly record struct SignatureStep(Signature Signature, EnergyBar Energy);
