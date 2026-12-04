namespace DiscGalaxy.Core;

/// <summary>
/// One weapon slot of the ship during a fight: its weapon, the time until it can fire again, and whether it ran
/// out of energy while the button was held (a beam then stays out until the button is released).
/// </summary>
public readonly record struct WeaponSlot(WeaponParameters Weapon, double ReloadLeft, bool LockedOut = false)
{
    /// <summary>Rounding slack: a reload of 0.2 s counted down in steps of 1/60 s may end a hair above zero.</summary>
    private const double Tolerance = 1e-9;

    public bool IsReady => ReloadLeft <= Tolerance;

    /// <summary>Each slot reloads on its own clock, whether or not it is the one firing; releasing the button lifts a lockout.</summary>
    public WeaponSlot Reloaded(double deltaSeconds, bool fireHeld)
    {
        return this with { ReloadLeft = Math.Max(0, ReloadLeft - deltaSeconds), LockedOut = LockedOut && fireHeld };
    }
}
