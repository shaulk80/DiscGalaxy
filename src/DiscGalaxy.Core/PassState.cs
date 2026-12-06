namespace DiscGalaxy.Core;

/// <summary>
/// An enemy's place in its pass cycle (<see cref="PassCycle"/>). The default is the start of a run-in.
/// </summary>
/// <param name="Seconds">Time since the phase began.</param>
/// <param name="Bearing">
/// Radians, the direction from the player's ship that the phase is about: in a swing-out and a run-in, the bearing it
/// attacks from; in a break-away, the side it came from (it leaves on the other side). Unused in a regroup.
/// </param>
/// <param name="Fired">True once its gun fired in this phase; a run-in ends after its burst.</param>
public readonly record struct PassState(PassPhase Phase, double Seconds, double Bearing, bool Fired = false)
{
    /// <summary>The start of a phase.</summary>
    public static PassState Begin(PassPhase phase, double bearing)
    {
        return new PassState(phase, 0, bearing);
    }
}
