namespace DiscGalaxy.Core;

/// <summary>
/// Spots a double tap on an input axis from its value in each step, so the dash needs no key of its own: the strafe
/// axis (Q or E) or the thrust (W, which has only the positive side). A press is the axis moving to a side it was
/// not on in the step before; two presses of the same side within the window make a double tap. The press that
/// completes one does not start the next.
/// </summary>
/// <param name="HeldSide">The axis side in the last step: -1 (Q, left), 0 or 1 (E, right; W).</param>
/// <param name="TappedSide">The side of the last press that may still become a double tap, or 0.</param>
/// <param name="SinceTap">Seconds since that press.</param>
public readonly record struct DoubleTap(int HeldSide, int TappedSide, double SinceTap)
{
    /// <param name="axis">The axis value of this step (<see cref="ShipInput.Strafe"/> or <see cref="ShipInput.Thrust"/>).</param>
    /// <param name="windowSeconds">The longest time between the two presses.</param>
    public DoubleTapStep Step(double axis, double windowSeconds, double deltaSeconds)
    {
        var side = Math.Sign(axis);
        var since = SinceTap + deltaSeconds;
        var pressed = side != 0 && side != HeldSide;
        if (!pressed)
        {
            return new DoubleTapStep(this with { HeldSide = side, SinceTap = since }, 0);
        }

        if (side == TappedSide && since <= windowSeconds)
        {
            return new DoubleTapStep(new DoubleTap(side, 0, since), side);
        }

        return new DoubleTapStep(new DoubleTap(side, side, 0), 0);
    }
}
