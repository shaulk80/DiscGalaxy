namespace DiscGalaxy.Core;

/// <summary>What a bump between a body (a ship, a target, another piece) and a loose piece does to both (<see cref="LooseDebris"/>).</summary>
/// <param name="Piece">The piece after the bump.</param>
/// <param name="Shift">How far the bump moves the body; nothing for a light piece, which alone gives way.</param>
/// <param name="Way">Unit vector away from the piece, the way the bump pushes the body.</param>
/// <param name="Impulse">How hard it pushes: mass, as a share of the balanced hull's, times pixels per second.</param>
internal readonly record struct LooseBump(LoosePiece Piece, Vec2 Shift, Vec2 Way, double Impulse)
{
    /// <summary>What the bump adds to the velocity of a body of that mass.</summary>
    public Vec2 VelocityChange(double mass)
    {
        return Way * (Impulse / mass);
    }
}
