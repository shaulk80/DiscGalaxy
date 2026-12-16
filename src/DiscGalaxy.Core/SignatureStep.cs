namespace DiscGalaxy.Core;

/// <summary>
/// The signature system after one step (<see cref="Signature.Step"/>), the energy bar after paying for a start, and
/// whether it started in this step (Ram's lunge kicks the ship then, <see cref="Ship.Step"/>).
/// </summary>
public readonly record struct SignatureStep(Signature Signature, EnergyBar Energy, bool Started = false);
