namespace DiscGalaxy.Core;

/// <summary>
/// Player intent for one step. Thrust and Brake are 0 to 1. Turn is -1 (counter-clockwise) to 1 (clockwise),
/// Strafe is -1 (to the ship's left) to 1 (to its right). Drift turns flight assist off (<see cref="DriftKey"/>). Afterburner is Shift
/// held; whether it burns depends on the energy bar (<see cref="Ship.Step"/>). Shield is the right mouse button
/// held, which raises the shield on the same terms. Signature is F held; pressing it starts the hull's signature
/// system (<see cref="Core.Signature"/>).
/// </summary>
public readonly record struct ShipInput(double Thrust, double Brake, double Turn, double Strafe, bool Drift, bool Afterburner, bool Shield = false, bool Signature = false)
{
    /// <summary>No keys held: flight assist on, no engine push, shield down.</summary>
    public static ShipInput None => new(0, 0, 0, 0, false, false);
}
