namespace DiscGalaxy.Core;

/// <summary>
/// One weapon slot of the ship during a fight: its weapon, the time until it can fire again, and whether it ran
/// out of energy while the button was held (a beam then stays out until the button is released).
/// </summary>
public readonly record struct WeaponSlot(WeaponParameters Weapon, double ReloadLeft, bool LockedOut = false)
{
    /// <summary>Rounding slack: a reload of 0.2 s counted down in steps of 1/60 s may end a hair above zero.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>Where the slot fires from and how it aims (<see cref="HullSlot.Hardpoint"/>); left out, a turret at the ship's center.</summary>
    public Hardpoint Hardpoint { get; init; }

    public bool IsReady => ReloadLeft <= Tolerance;

    /// <summary>It would fire in this step if the bar can pay: a cannon or launcher when loaded, a beam unless it is out.</summary>
    public bool IsDue => Weapon.Kind == WeaponKind.Beam ? !LockedOut : IsReady;

    /// <summary>How much of the reload is left, from 1 (just fired) to 0 (loaded); always 0 for a beam.</summary>
    public double ReloadFraction => Weapon.Reload > 0 ? Math.Clamp(ReloadLeft / Weapon.Reload, 0, 1) : 0;

    /// <summary>After a shot: the reload starts (a beam has none).</summary>
    public WeaponSlot Fired()
    {
        return this with { ReloadLeft = Weapon.Reload };
    }

    /// <summary>The bar could not pay for its shot: a beam goes out until the button is released; a cannon or launcher just waits.</summary>
    public WeaponSlot RanDry()
    {
        return Weapon.Kind == WeaponKind.Beam ? this with { LockedOut = true } : this;
    }

    /// <summary>Each slot reloads on its own clock, whether or not it is the one firing; releasing the button lifts a lockout.</summary>
    public WeaponSlot Reloaded(double deltaSeconds, bool fireHeld)
    {
        return this with { ReloadLeft = Math.Max(0, ReloadLeft - deltaSeconds), LockedOut = LockedOut && fireHeld };
    }
}
