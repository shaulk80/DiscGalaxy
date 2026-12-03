namespace DiscGalaxy.Core;

/// <summary>
/// Whether the afterburner burned in the last step, and whether it is locked out: once the bar runs empty under
/// it, it stays off until Shift is released, so it does not sputter on the trickle of recharge.
/// </summary>
public readonly record struct AfterburnerState(bool Burning, bool LockedOut)
{
    public static AfterburnerState Off => new(false, false);
}
