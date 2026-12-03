namespace DiscGalaxy.Core;

/// <summary>
/// Player intent for one step. Thrust and Brake are 0 to 1. Turn is -1 (counter-clockwise) to 1 (clockwise),
/// Strafe is -1 (to the ship's left) to 1 (to its right). Drift turns flight assist off.
/// </summary>
public readonly record struct ShipInput(double Thrust, double Brake, double Turn, double Strafe, bool Drift)
{
    /// <summary>No keys held: flight assist on, no engine push.</summary>
    public static ShipInput None => new(0, 0, 0, 0, false);
}
